using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using Grasshopper.Kernel;
using Rhino.Geometry;

namespace DendroGH {
    public sealed class VolumeJob {
        internal string Error;
        internal CancellationToken Token;
        private DendroVolume pending;
        private CancellationTokenRegistration registration;
        internal VolumeJob (DendroVolume result, CancellationToken token) {
            Token = token;
            pending = result;
            registration = token.Register (() => Interlocked.Exchange (ref pending, null)?.Dispose ());
        }
        internal DendroVolume Take () {
            registration.Dispose ();
            return Interlocked.Exchange (ref pending, null);
        }

        [StructLayout (LayoutKind.Sequential)]
        private struct Memory {
            public uint Length, Load;
            public ulong Total, Available, Commit, FreeCommit, Virtual, FreeVirtual, Extended;
        }
        [DllImport ("kernel32.dll")]
        private static extern bool GlobalMemoryStatusEx (ref Memory memory);
        internal static bool Limited (int cores, ulong total, ulong free, ulong commit) =>
            cores < 4 || total == 0 || Math.Min (free, commit) < Math.Max (2UL << 30, total / 4);
        private static bool Constrained () {
            var m = new Memory { Length = (uint)Marshal.SizeOf (typeof (Memory)) };
            return !GlobalMemoryStatusEx (ref m) || Limited (Environment.ProcessorCount, m.Total, m.Available, m.FreeCommit);
        }
        private static readonly SemaphoreSlim admission = new SemaphoreSlim (1, 1);
        private static readonly SemaphoreSlim slots = new SemaphoreSlim (2, 2);
        internal static async Task<VolumeJob> Run (Func<CancellationToken, DendroVolume> compute, CancellationToken token) {
            try {
                for (int attempt = 0; ; ++attempt) {
                    int held = 0;
                    try {
                        // Only one waiter may reserve both slots, so two retries cannot deadlock.
                        await admission.WaitAsync (token).ConfigureAwait (false);
                        try {
                            await slots.WaitAsync (token).ConfigureAwait (false);
                            held = 1;
                            if (attempt != 0 || Constrained ()) {
                                await slots.WaitAsync (token).ConfigureAwait (false);
                                held = 2;
                            }
                        } finally { admission.Release (); }
                        token.ThrowIfCancellationRequested ();
                        DendroVolume.DendroSerial (held == 2);
                        DendroVolume result = null;
                        try {
                            result = compute (token);
                            if (DendroVolume.DendroAllocationFailed ()) throw new OutOfMemoryException ();
                            var job = new VolumeJob (result, token);
                            result = null;
                            return job;
                        } finally {
                            result?.Dispose ();
                            DendroVolume.DendroSerial (false);
                        }
                    } catch (OutOfMemoryException) when (attempt == 0) {
                        // Retry from the immutable inputs, never resume a partly mutated grid.
                    } finally { if (held > 0) slots.Release (held); }
                }
            } catch (OperationCanceledException) when (token.IsCancellationRequested) { return null; }
            catch (Exception ex) { return new VolumeJob (null, token) { Error = ex.Message }; }
        }
    }

    public abstract class VolumeTaskComponent : GH_TaskCapableComponent<VolumeJob> {
        protected VolumeTaskComponent (string name, string nick, string description, string category, string panel)
            : base (name, nick, description, category, panel) { }
        private CancellationTokenSource generation;
        private void Retire () {
            generation?.Cancel ();
            generation?.Dispose ();
            generation = null;
        }
        public override void RemovedFromDocument (GH_Document document) {
            Retire ();
            base.RemovedFromDocument (document);
        }
        protected abstract Func<CancellationToken, DendroVolume> Prepare (IGH_DataAccess DA);
        protected static Func<CancellationToken, DendroVolume> Points (List<Point3d> points, List<double> radii, DendroSettings settings) {
            var snapshot = settings.Normalized ();
            return token => {
                var result = new DendroVolume ();
                try { result.CreateFromPoints (points, radii, snapshot, token); return result; }
                catch { result.Dispose (); throw; }
            };
        }
        protected sealed override void SolveInstance (IGH_DataAccess DA) {
            VolumeJob job = null;
            if (InPreSolve || !GetSolveResults (DA, out job)) {
                if (DA.Iteration == 0 || generation == null) {
                    Retire ();
                    generation = CancellationTokenSource.CreateLinkedTokenSource (CancelToken);
                }
                var token = generation.Token;
                var compute = Prepare (DA);
                if (InPreSolve) {
                    // Keep the task index aligned even for missing/invalid tree branches.
                    TaskList.Add (compute == null ? Task.FromResult<VolumeJob> (null) : Task.Run (() => VolumeJob.Run (compute, token)));
                    return;
                }
                if (compute == null) return;
                job = VolumeJob.Run (compute, token).GetAwaiter ().GetResult ();
            }
            if (job == null) return;
            var result = job.Take ();
            try {
                if (job.Token.IsCancellationRequested || CancelToken.IsCancellationRequested || generation == null || job.Token != generation.Token) return;
                if (result?.IsEmptyResult == true)
                    AddRuntimeMessage (GH_RuntimeMessageLevel.Remark, "Boolean result is empty.");
                else if (result?.IsValid != true)
                    AddRuntimeMessage (GH_RuntimeMessageLevel.Error, job.Error ?? Name + " failed. Check inputs and settings.");
                else if (DA.SetData (0, new VolumeGOO (result, true))) result = null;
            } finally { result?.Dispose (); }
        }
    }
}
