using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using Rhino.Geometry;

namespace DendroGH {
    /// <summary>
    /// c# wrapper for c++ api. this holds all external dll calls and is
    /// primary point of communication with all openvdb functions. the mGrid
    /// member is a pointer to a c++ class and all DendroVolume methods operate
    /// specific functions on that c++ mGrid class
    /// </summary>
    public class DendroVolume : IDisposable {

#region PInvokes
#if UNIX
        const string Native = "libDendroAPI.dylib";
#else
        const string Native = "DendroAPI.dll";
#endif
        [DllImport(Native, CallingConvention = CallingConvention.Cdecl)]
        static private extern IntPtr DendroCreate ();
        [DllImport(Native, CallingConvention = CallingConvention.Cdecl)]
        static private extern void DendroDelete (IntPtr grid);
        [DllImport(Native, CallingConvention = CallingConvention.Cdecl)]
        static private extern IntPtr DendroDuplicate (IntPtr grid);
        [DllImport(Native, CallingConvention = CallingConvention.Cdecl)]
        [return: MarshalAs(UnmanagedType.I1)]
        static private extern bool DendroIsValidGrid (IntPtr grid);
        [DllImport(Native, CallingConvention = CallingConvention.Cdecl)]
        [return: MarshalAs(UnmanagedType.I1)]
        static private extern bool DendroRead (IntPtr grid, string filename);
        [DllImport(Native, CallingConvention = CallingConvention.Cdecl)]
        [return: MarshalAs(UnmanagedType.I1)]
        static private extern bool DendroWrite (IntPtr grid, string filename);
        [DllImport(Native, CallingConvention = CallingConvention.Cdecl)]
        [return: MarshalAs(UnmanagedType.I1)]
        static private extern bool DendroPointsCancelable(IntPtr grid, Point3d[] points, int pCount, double[] radii, int rCount, double voxelSize, double bandwidth, CancelCheck cancel);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate int CancelCheck ();
        [DllImport(Native, CallingConvention = CallingConvention.Cdecl)]
        [return: MarshalAs(UnmanagedType.I1)]
        static private extern bool DendroTransform (IntPtr grid, double[] matrix, int mCount);
        [DllImport(Native, CallingConvention = CallingConvention.Cdecl)]
        static public extern void DendroUnion (IntPtr grid, IntPtr csgGrid);
        [DllImport(Native, CallingConvention = CallingConvention.Cdecl)]
        static public extern void DendroDifference (IntPtr grid, IntPtr csgGrid);
        [DllImport(Native, CallingConvention = CallingConvention.Cdecl)]
        static public extern void DendroIntersection (IntPtr grid, IntPtr csgGrid);
        [DllImport(Native, CallingConvention = CallingConvention.Cdecl)]
        static public extern void DendroOffset (IntPtr grid, double amount);
        [DllImport(Native, CallingConvention = CallingConvention.Cdecl)]
        static public extern void DendroOffsetMask (IntPtr grid, double amount, IntPtr mask, double min, double max, [MarshalAs(UnmanagedType.I1)] bool invert);
        [DllImport(Native, CallingConvention = CallingConvention.Cdecl)]
        static public extern void DendroSmooth (IntPtr grid, int type, int iterations, int width);
        [DllImport(Native, CallingConvention = CallingConvention.Cdecl)]
        static public extern void DendroSmoothMask (IntPtr grid, int type, int iterations, int width, IntPtr mask, double min, double max, [MarshalAs(UnmanagedType.I1)] bool invert);
        [DllImport(Native, CallingConvention = CallingConvention.Cdecl)]
        static public extern void DendroBlend (IntPtr bGrid, IntPtr eGrid, double bPosition, double bEnd);
        [DllImport(Native, CallingConvention = CallingConvention.Cdecl)]
        static public extern void DendroBlendMask (IntPtr bGrid, IntPtr eGrid, double bPosition, double bEnd, IntPtr mask, double min, double max, [MarshalAs(UnmanagedType.I1)] bool invert);
        [DllImport(Native, CallingConvention = CallingConvention.Cdecl)]
        [return: MarshalAs(UnmanagedType.I1)]
        static private extern bool DendroClosest64(IntPtr grid, [In, Out] Point3d[] vertices, int count);
        [DllImport(Native, CallingConvention = CallingConvention.Cdecl)]
        [return: MarshalAs(UnmanagedType.I1)]
        private static extern bool DendroFromMesh64(IntPtr grid, Point3d[] vertices, int n, int[] faces, int m, double dx, double band);
        [DllImport(Native, CallingConvention = CallingConvention.Cdecl)]
        [return: MarshalAs(UnmanagedType.I1)]
        private static extern bool DendroMeshSize(IntPtr grid, double iso, double adaptivity, out int n, out int m);
        [DllImport(Native, CallingConvention = CallingConvention.Cdecl)]
        [return: MarshalAs(UnmanagedType.I1)]
        private static extern bool DendroCopyMesh(IntPtr grid, [Out] Point3d[] vertices, int n, [Out] MeshFace[] faces, int m);
        [DllImport(Native, CallingConvention = CallingConvention.Cdecl)]
        private static extern void DendroClearMesh(IntPtr grid);
        [DllImport(Native, CallingConvention = CallingConvention.Cdecl)]
        private static extern int DendroCsgStatus(IntPtr grid, IntPtr other, int op, [MarshalAs(UnmanagedType.I1)] bool prune);
        [DllImport(Native, CallingConvention = CallingConvention.Cdecl)]
        internal static extern void DendroSerial([MarshalAs(UnmanagedType.I1)] bool value);
        [DllImport(Native, CallingConvention = CallingConvention.Cdecl)]
        [return: MarshalAs(UnmanagedType.I1)]
        internal static extern bool DendroAllocationFailed();
        [DllImport(Native, CallingConvention = CallingConvention.Cdecl)]
        private static extern long DendroBytes(IntPtr grid);
        [DllImport(Native, CallingConvention = CallingConvention.Cdecl)]
        [return: MarshalAs(UnmanagedType.I1)]
        private static extern bool DendroPreviewSize(IntPtr grid, out int n, out int m);
#endregion PInvokes

#region Members
        private IntPtr mGrid; // stores pointer to grid in c++
        private Mesh mDisplay; // mesh representation of volume used for visualization
        private bool mValid; // volume validity
        private long pressure;
        private Mesh preview;
        private WeakReference<Mesh> exportCache;
        private double exportIso, exportAdaptivity;
        internal Mesh Preview {
            get {
                lock (meshLock) {
                    if (!IsValid) return null;
                    if (!mDisplayDirty && mDisplay != null && mDisplayIsoValue == 0) return mDisplay;
                    return preview ?? (preview = Extract (new DendroSettings (), true));
                }
            }
        }
        private bool mDisplayDirty = true;
        private bool mHasDisplaySettings;
        private double mDisplayIsoValue;
        private double mDisplayAdaptivity;
#endregion Members

#region Constructors
        /// <summary>
        /// default constructor
        /// </summary>
        public DendroVolume () { Grid = DendroCreate (); }
        public DendroVolume (DendroVolume vCopy) {
            Grid = vCopy?.IsValid == true ? vCopy.DuplicateGrid () : DendroCreate ();
            IsValid = Grid != IntPtr.Zero && vCopy?.IsValid == true;
        }
        public DendroVolume (string vFile) : this () { Read (vFile); }
        public DendroVolume (Mesh vMesh, DendroSettings vSettings) : this () { CreateFromMesh (vMesh, vSettings); }
        public DendroVolume (List<Point3d> vPoints, List<double> vRadius, DendroSettings vSettings) : this () {
            CreateFromPoints (vPoints, vRadius, vSettings);
        }
        public DendroVolume (List<Curve> vCurves, List<double> vRadius, DendroSettings vSettings) : this () {
            CreateFromCurves (vCurves, vRadius, vSettings);
        }
        public void Dispose () {
            Dispose (true);
        }

        /// <summary>
        /// protected implementation of dispose pattern
        /// </summary>
        /// <param name="bDisposing">holds value indicating if this was called from dispose or finalizer</param>
        protected virtual void Dispose (bool bDisposing) {
            var handle = System.Threading.Interlocked.Exchange (ref mGrid, IntPtr.Zero);
            if (handle == IntPtr.Zero) return;
            DendroDelete (handle);
            if (bDisposing) preview?.Dispose ();
            preview = null;
            exportCache = null;

            // Release the managed preview mesh as soon as the native grid is released.
            if (bDisposing) mDisplay?.Dispose ();
            mDisplay = null;
            this.IsValid = false;
            this.mDisplayDirty = false;

            if (bDisposing) GC.SuppressFinalize (this);
            }

            /// <summary>
            /// destructor
            /// </summary>
            ~DendroVolume () {
                Dispose (false);
            }

        /// <summary>
        /// duplicate the volume grid
        /// </summary>
        /// <remarks>
        /// needed in addition to the copy contructor in order to duplicate just the c++ grid class
        /// </remarks>
        /// <returns>returns pointer to c++ grid</returns>
        public IntPtr DuplicateGrid () {
            // pinvoke grid duplication
            var copy = DendroDuplicate (this.Grid);
            GC.KeepAlive (this);
            return copy;
        }
#endregion Constructors

#region Properties
        /// <summary>
        /// volume validity property
        /// </summary>
        /// <returns>boolean value of volume validity</returns>
        public bool IsValid {
            get {
                if (this.Grid == IntPtr.Zero) return false;
                return this.mValid;
            }
            private set {
                this.mValid = value;
                long bytes = value ? DendroBytes (Grid) : 0;
                if (bytes > pressure) GC.AddMemoryPressure (bytes - pressure);
                if (bytes < pressure) GC.RemoveMemoryPressure (pressure - bytes);
                pressure = bytes;
            }
        }

        /// <summary>
        /// volume grid pointer property
        /// </summary>
        /// <returns>pointer to c++ grid</returns>
        public IntPtr Grid {
            get {
                return this.mGrid;
            }
            private set {
                this.mGrid = value;
            }
        }

        /// <summary>
        /// volume mesh represention for visualization
        /// </summary>
        /// <returns>mesh representation of volume</returns>
        public Mesh Display {
            get {
                EnsureDisplay ();
                return mDisplay ?? (mDisplay = new Mesh ());
            }
            private set {
                if (!ReferenceEquals (mDisplay, value)) mDisplay?.Dispose ();
                this.mDisplay = value;
            }
        }
#endregion Properties

#region Methods
        /// <summary>
        /// read a vdb file and build volume
        /// </summary>
        /// <param name="vFile">full path and name of vdb file to read (vdb extension)</param>
        /// <returns>boolean value for whether reading was successful</returns>
        public bool Read (string vFile) {
            if (!File.Exists (vFile)) {
                return false;
            }

            // pinvoke file read function
            this.IsValid = DendroRead (this.Grid, vFile);

            if (!this.IsValid) {
                return false;
            }

            MarkDisplayDirty ();

            return true;
        }

        /// <summary>
        /// write volume to a vdb file
        /// </summary>
        /// <param name="vFile">full path and name of vdb file to write (vdb extension)</param>
        /// <returns>boolean value for whether file write was successful</returns>
        public bool Write (string vFile) {
            // pinvoke file writing function
            bool written = IsValid && DendroWrite (Grid, vFile);
            GC.KeepAlive (this);
            if (!written)
                return false;

            if (!File.Exists (vFile)) {
                return false;
            }

            return true;
        }

        /// <summary>
        /// build a volume from a mesh input
        /// </summary>
        /// <param name="vMesh">mesh to build volume from</param>
        /// <param name="vSettings">voxelization settings to be used</param>
        /// <returns>boolean value for whether volume was built successfully</returns>
        public bool CreateFromMesh (Mesh vMesh, DendroSettings vSettings) {
            if (vMesh == null || !vMesh.IsValid || vSettings == null)
                return false;

            vSettings = vSettings.Normalized ();
            if (vMesh.Faces.Count == 0) return false;
            Point3d[] vertices = vMesh.Vertices.ToPoint3dArray ();
            int[] faces = vMesh.Faces.ToIntArray (true);
            IsValid = DendroFromMesh64 (Grid, vertices, checked(vertices.Length * 3), faces, faces.Length, vSettings.VoxelSize, vSettings.Bandwidth);
            MarkDisplayDirty ();
            return IsValid;
        }

        /// <summary>
        /// build a volume from a supplied list of points
        /// </summary>
        /// <remark>must supply a single radius value or a list of radii equal to the number of points supplied</remark>
        /// <param name="vPoints">point set to build volume from</param>
        /// <param name="vRadius">radius values for each point</param>
        /// <param name="vSettings">voxelization settings to be used</param>
        /// <returns>boolean value for whether volume was built successfully</returns>
        public bool CreateFromPoints (List<Point3d> vPoints, List<double> vRadius, DendroSettings vSettings) {
            return CreateFromPoints (vPoints, vRadius, vSettings, System.Threading.CancellationToken.None);
        }
        internal bool CreateFromPoints (List<Point3d> vPoints, List<double> vRadius, DendroSettings vSettings, System.Threading.CancellationToken token) {
            if (vPoints == null || vRadius == null || vSettings == null || vPoints.Count == 0 ||
                vRadius.Count == 0 || (vRadius.Count != 1 && vRadius.Count != vPoints.Count) ||
                vPoints.Any (p => !p.IsValid) || vRadius.Any (r => double.IsNaN (r) || double.IsInfinity (r) || r <= 0)) return false;
            vSettings = vSettings.Normalized ();
            var points = vPoints.ToArray ();
            var radii = vRadius.ToArray ();
            IsValid = DendroPointsCancelable (Grid, points, checked (points.Length * 3), radii, radii.Length,
                vSettings.VoxelSize, vSettings.Bandwidth, token.CanBeCanceled ? new CancelCheck (() => token.IsCancellationRequested ? 1 : 0) : null);
            MarkDisplayDirty ();
            return IsValid;
        }
        /// <summary>
        /// build a volume from a supplied list of curves
        /// </summary>
        /// <remark>must supply a single radius value or a list of radii equal to the number of curves supplied</remark>
        /// <param name="vCurves">curves to build volume from</param>
        /// <param name="vRadius">radius values for each curve</param>
        /// <param name="vSettings">voxelization settings to be used</param>
        /// <returns>boolean value for whether volume was built successfully</returns>
        public bool CreateFromCurves (List<Curve> vCurves, List<double> vRadius, DendroSettings vSettings) {
            return SampleCurves (vCurves, vRadius, vSettings, out var points, out var radii) && CreateFromPoints (points, radii, vSettings);
        }
        internal static bool SampleCurves (List<Curve> vCurves, List<double> vRadius, DendroSettings vSettings,
            out List<Point3d> points, out List<double> radii) {
            points = null;
            radii = null;
            // there were no curves/radius supplied so exit
            if (vCurves == null || vRadius == null || vSettings == null || vCurves.Count == 0 || vRadius.Count == 0)
                return false;

            vSettings = vSettings.Normalized ();
            if (vCurves.Any (c => c == null || !c.IsValid) || vRadius.Any (r => Double.IsNaN (r) || Double.IsInfinity (r) || r <= 0.0))
                return false;

            bool uniform = vRadius.Count == 1;
            if (!uniform && vRadius.Count != vCurves.Count) return false;
            points = new List<Point3d> ();
            radii = uniform ? vRadius : new List<double> ();
            for (int i = 0; i < vCurves.Count; i++) {
                double radius = vRadius[uniform ? 0 : i];
                if (radius < 1.5 * vSettings.VoxelSize || radius > 100 * vSettings.VoxelSize) continue;
                var sampled = CurveToPoints (vCurves[i], radius, vSettings.VoxelSize);
                if (sampled == null) return false;
                points.AddRange (sampled);
                if (!uniform) radii.AddRange (Enumerable.Repeat (radius, sampled.Count));
            }
            return points.Count > 0;
        }
        /// <summary>
        /// gets the world axis aligned boundingbox for the volume
        /// </summary>
        /// <returns>boundingbox of the geometry in world coordinates or BoundingBox.Empty if not bounding box could be found</returns>
        public BoundingBox GetBoundingBox () {
            return this.Display.GetBoundingBox (true);
        }

        /// <summary>
        /// gets the world axis aligned boundingbox for the transformed volume
        /// </summary>
        /// <param name="xform">transformation to apply to object prior to the bounding box computation</param>
        /// <returns>accurate boundingbox of the transformed geometry in world coordinates or BoundingBox.Empty if not bounding box could be found</returns>
        public BoundingBox GetBoundingBox (Transform xform) {
            return this.Display.GetBoundingBox (xform);
        }

        /// <summary>
        /// transform volume from supplied matrix
        /// </summary>
        /// <param name="xform">transform to apply to volume</param>
        /// <returns>boolean value for whether transform was successful</returns>
        public bool Transform (Transform xform) {
            if (!xform.IsValid)
                return false;

            // convert transform to flat array
            double[] matrix = {
                xform.M00, xform.M01, xform.M02, xform.M03,
                xform.M10, xform.M11, xform.M12, xform.M13,
                xform.M20, xform.M21, xform.M22, xform.M23,
                xform.M30, xform.M31, xform.M32, xform.M33
            };

            // pinvoke transform on grid
            this.IsValid = DendroTransform (this.Grid, matrix, matrix.Length);

            if (!this.IsValid)
                return false;

            MarkDisplayDirty ();
            return true;
        }

        /// <summary>
        /// compute a boolean difference of a volume
        /// </summary>
        /// <param name="vSubract">volume to subtract with</param>
        /// <returns>new volume with the resulting difference</returns>
        public DendroVolume BooleanDifference (DendroVolume vSubract) => Boolean (new[]{vSubract}, 1);
        public DendroVolume BooleanDifference (List<DendroVolume> vSubtract) => Boolean (vSubtract, 1);
        public DendroVolume BooleanIntersection (DendroVolume vIntersect) => Boolean (new[]{vIntersect}, 2);
        public DendroVolume BooleanIntersection (List<DendroVolume> vIntersect) => Boolean (vIntersect, 2);
        public DendroVolume BooleanUnion (DendroVolume vUnion) => Boolean (new[]{vUnion}, 0);
        public DendroVolume BooleanUnion (List<DendroVolume> vUnion) => Boolean (vUnion, 0);

        public bool IsEmptyResult { get; private set; }
        internal DendroVolume Boolean (IList<DendroVolume> operands, int op, System.Threading.CancellationToken token = default) {
            if (!IsValid || operands == null || operands.Count == 0 || operands.Any (v => v == null || !v.IsValid))
                return new DendroVolume ();
            token.ThrowIfCancellationRequested ();
            var result = new DendroVolume (this);
            try {
                int start = op == 0 && ReferenceEquals (this, operands[0]) ? 1 : 0;
                for (int i = start; i < operands.Count; ++i) {
                    token.ThrowIfCancellationRequested ();
                    int status = DendroCsgStatus (result.Grid, operands[i].Grid, op, i == operands.Count - 1);
                    if (status == -3) throw new OutOfMemoryException ();
                    if (status != 1) {
                        result.IsEmptyResult = status == 0;
                        result.Dispose ();
                        return result;
                    }
                }
                result.RefreshValidity ();
                return result;
            } catch { result.Dispose (); throw; }
            finally { GC.KeepAlive (operands); }
        }

        private DendroVolume Filter (Action<IntPtr> apply) {
            var result = new DendroVolume (this);
            try {
                apply (result.Grid);
                result.RefreshValidity ();
                if (!result.IsValid) result.Dispose ();
                return result;
            } catch { result.Dispose (); throw; }
            finally { GC.KeepAlive (apply); }
        }
        public DendroVolume Offset (double amount) => OffsetCore (amount, null);
        public DendroVolume Offset (double amount, DendroMask vMask) => vMask == null ? new DendroVolume () : OffsetCore (amount, vMask);
        private DendroVolume OffsetCore (double amount, DendroMask mask) {
            if (!IsValid || double.IsNaN (amount) || float.IsInfinity ((float)amount) || mask?.IsValid == false) return new DendroVolume ();
            return Filter (g => {
                if (mask == null) DendroOffset (g, amount);
                else DendroOffsetMask (g, amount, mask.Volume.Grid, mask.Min, mask.Max, mask.Invert);
            });
        }
        public DendroVolume Smooth (int sType, int sIterations, int sWidth = 1) => SmoothCore (sType, sIterations, sWidth, null);
        public DendroVolume Smooth (int sType, int sIterations, DendroMask vMask, int sWidth = 1) =>
            vMask == null ? new DendroVolume () : SmoothCore (sType, sIterations, sWidth, vMask);
        private DendroVolume SmoothCore (int type, int iterations, int width, DendroMask mask) {
            if (!IsValid || mask?.IsValid == false || width >= int.MaxValue / 2) return new DendroVolume ();
            if (type < 0 || type > 3) type = 1;
            iterations = Math.Max (1, iterations);
            width = Math.Max (1, width);
            return Filter (g => {
                if (mask == null) DendroSmooth (g, type, iterations, width);
                else DendroSmoothMask (g, type, iterations, width, mask.Volume.Grid, mask.Min, mask.Max, mask.Invert);
            });
        }
        public DendroVolume Blend (DendroVolume bVolume, double bPosition, double bEnd) => BlendCore (bVolume, bPosition, bEnd, null);
        public DendroVolume Blend (DendroVolume bVolume, double bPosition, double bEnd, DendroMask vMask) =>
            vMask == null ? new DendroVolume () : BlendCore (bVolume, bPosition, bEnd, vMask);
        private DendroVolume BlendCore (DendroVolume target, double position, double end, DendroMask mask) {
            if (!IsValid || target?.IsValid != true || mask?.IsValid == false || double.IsNaN (position) || double.IsInfinity (position) ||
                double.IsNaN (end) || float.IsInfinity ((float)end)) return new DendroVolume ();
            position = 1 - Math.Min (1, Math.Max (0, position));
            end = Math.Max (1, end);
            return Filter (g => {
                if (mask == null) DendroBlend (g, target.Grid, position, end);
                else DendroBlendMask (g, target.Grid, position, end, mask.Volume.Grid, mask.Min, mask.Max, mask.Invert);
            });
        }
        public List<Point3d> ClosestPoint (List<Point3d> vPoints) {
            if (!IsValid || vPoints == null || vPoints.Count == 0) return new List<Point3d> ();
            Point3d[] points = vPoints.ToArray ();
            bool ok = DendroClosest64 (Grid, points, points.Length);
            GC.KeepAlive (this);
            return ok ? new List<Point3d> (points) : new List<Point3d> ();
        }
        #endregion Methods

#region Display
        /// <summary>
        /// update the mesh representation of the volume
        /// </summary>
        private void MarkDisplayDirty () {
            exportCache = null;
            preview?.Dispose ();
            preview = null;
            Display = null;
            this.mDisplayDirty = true;
            this.mHasDisplaySettings = false;
        }

        private void RefreshValidity () {
            this.IsValid = this.Grid != IntPtr.Zero && DendroIsValidGrid (this.Grid);
        }

        private void EnsureDisplay () {
            if (this.IsValid && this.mDisplayDirty)
                this.UpdateDisplay ();
        }
        public void UpdateDisplay () => UpdateDisplay (new DendroSettings { IsoValue = 0, Adaptivity = 0 });

        public void UpdateDisplay (DendroSettings settings) {
            if (!IsValid || settings == null) return;
            settings = settings.Normalized ();
            if (Matches (settings)) return;
            Display = Extract (settings);
            mDisplayDirty = false;
            mHasDisplaySettings = true;
            mDisplayIsoValue = settings.IsoValue;
            mDisplayAdaptivity = settings.Adaptivity;
        }

        private bool Matches (DendroSettings s) => !mDisplayDirty && mHasDisplaySettings &&
            mDisplayIsoValue == s.IsoValue && mDisplayAdaptivity == s.Adaptivity;

        public Mesh CreateMesh (DendroSettings settings) {
            if (!IsValid || settings == null) return new Mesh ();
            settings = settings.Normalized ();
            lock (meshLock) {
                if (Matches (settings)) return mDisplay.DuplicateMesh ();
                if (exportCache != null && exportIso == settings.IsoValue && exportAdaptivity == settings.Adaptivity &&
                    exportCache.TryGetTarget (out Mesh cached)) return (Mesh)cached.DuplicateShallow ();
                var output = Extract (settings);
                if (output.Faces.Count > 0) {
                    exportIso = settings.IsoValue;
                    exportAdaptivity = settings.Adaptivity;
                    exportCache = new WeakReference<Mesh> (output);
                    return (Mesh)output.DuplicateShallow ();
                }
                return output;
            }
        }

        private readonly object meshLock = new object ();
        internal Mesh CreateRepairedMesh (DendroSettings s, out int removed) {
            var mesh = Extract (s.Normalized (), repair: true);
            removed = 0;
            try {
                if (mesh.Faces.Count != 0) RepairMesh (mesh, out removed, out _);
                return mesh;
            } catch { mesh.Dispose (); throw; }
        }
        private Mesh Extract (DendroSettings s, bool lowDetail = false, bool repair = false) {
            var mesh = new Mesh ();
            try {
                Point3d[] vertices;
                MeshFace[] faces;
                lock (meshLock) {
                    try {
                        int n, m;
                        bool found = lowDetail ? DendroPreviewSize (Grid, out n, out m) : DendroMeshSize (Grid, s.IsoValue, s.Adaptivity, out n, out m);
                        if (!found) return mesh;
                        vertices = new Point3d[n];
                        faces = new MeshFace[m];
                        if (!DendroCopyMesh (Grid, vertices, n, faces, m)) return mesh;
                    } finally { DendroClearMesh (Grid); GC.KeepAlive (this); }
                }
                mesh.Vertices.UseDoublePrecisionVertices = true;
                mesh.Vertices.AddVertices (vertices);
                mesh.Faces.AddFaces (faces);
                if (repair) return mesh;
                mesh.Faces.CullDegenerateFaces ();
                mesh.Vertices.CullUnused ();
                Orient (mesh);
                return mesh;
            } catch { mesh.Dispose (); throw; }
        }

        private static void Orient (Mesh mesh) {
            if (mesh.IsClosed && mesh.SolidOrientation () < 0) mesh.Flip (true, true, true);
            mesh.Normals.ComputeNormals ();
        }

        public int RepairDisplayMesh () {
            RepairMesh (Display, out int removed, out _);
            mHasDisplaySettings = false;
            return removed;
        }
        public Mesh GetDisplayMesh (bool repair) => GetDisplayMesh (repair, out _, out _);
        public Mesh GetDisplayMesh (bool repair, out int removedFaces, out int disconnectedPieces) {
            Mesh result = Display.DuplicateMesh ();
            removedFaces = disconnectedPieces = 0;
            try { if (repair) RepairMesh (result, out removedFaces, out disconnectedPieces); }
            catch { result.Dispose (); throw; }
            return result;
        }

        private static void RepairMesh (Mesh mesh, out int removed, out int count) {
            int before = mesh.Faces.Count;
            mesh.Vertices.CombineIdentical (true, true);
            mesh.Faces.CullDegenerateFaces ();
            mesh.Vertices.CullUnused ();
            Mesh[] pieces = mesh.SplitDisjointPieces () ?? Array.Empty<Mesh> ();
            count = pieces.Length;
            try {
                if (count > 1) {
                    var areas = pieces.Select (p => {
                        using (var props = AreaMassProperties.Compute (p)) return props?.Area ?? double.NaN;
                    }).ToArray ();
                    double largest = areas.Max ();
                    double span = pieces.Max (p => p.GetBoundingBox (true).Diagonal.Length);
                    using (var keep = new Mesh ()) {
                        keep.Vertices.UseDoublePrecisionVertices = true;
                        for (int i = 0; i < count; ++i) {
                            var piece = pieces[i];
                            double size = piece.GetBoundingBox (true).Diagonal.Length;
                            bool tiny = areas[i] < largest * .001 && size < span * .03 && piece.Faces.Count < Math.Max (4, before * .001);
                            if (tiny && piece.IsClosed && piece.SolidOrientation () <= 0) tiny = false;
                            if (!tiny) keep.Append (piece);
                        }
                        if (keep.Faces.Count > 0 && keep.Faces.Count < mesh.Faces.Count) {
                            mesh.Faces.Clear ();
                            mesh.Vertices.Clear ();
                            mesh.Append (keep);
                        }
                    }
                }
            } finally { foreach (var piece in pieces) piece.Dispose (); }
            mesh.UnifyNormals ();
            Orient (mesh);
            removed = before - mesh.Faces.Count;
        }
#endregion Display

#region Helpers
        private static List<Point3d> CurveToPoints (Curve crv, double radius, double voxelSize) {
            double length = crv.GetLength ();
            double step = Math.Min (radius * .5, Math.Sqrt (radius * voxelSize));
            var points = new List<Point3d> { crv.PointAtStart };
            if (length > step) {
                var parameters = crv.DivideByLength (step, false);
                if (parameters == null) return null;
                double last = crv.Domain.Min;
                foreach (double t in parameters) {
                    AddSegment (crv, last, t, voxelSize * .125, points, 0);
                    last = t;
                }
                AddSegment (crv, last, crv.Domain.Max, voxelSize * .125, points, 0);
            } else AddSegment (crv, crv.Domain.Min, crv.Domain.Max, voxelSize * .125, points, 0);
            return points;
        }
        private static void AddSegment (Curve crv, double a, double b, double tolerance, List<Point3d> points, int depth) {
            if (b <= a) return;
            Point3d end = crv.PointAt (b);
            double mid = (a + b) * .5;
            var chord = new Line (points[points.Count - 1], end);
            if (depth < 12 && (!chord.IsValid || chord.DistanceTo (crv.PointAt (mid), true) > tolerance)) {
                AddSegment (crv, a, mid, tolerance, points, depth + 1);
                AddSegment (crv, mid, b, tolerance, points, depth + 1);
            } else points.Add (end);
        }
#endregion Helpers

    }
}
