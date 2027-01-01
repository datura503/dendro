using System;
using System.Collections.Generic;
using System.Linq;
using Grasshopper.Kernel;
using Grasshopper.Kernel.Types;
using Rhino.Geometry;

namespace DendroGH {
    public class CurveToVolume : VolumeTaskComponent {
        /// <summary>
        /// Initializes a new instance of the CurveToVolume class.
        /// </summary>
        public CurveToVolume () : base ("Curve To Volume", "vCurve",
            "Create a volume from a list of curves",
            DendroGHInfo.Label, "Convert") { }

        /// <summary>
        /// Registers all the input parameters for this component.
        /// </summary>
        protected override void RegisterInputParams (GH_Component.GH_InputParamManager pManager) {
            pManager.AddCurveParameter ("Curves", "C", "Curves", GH_ParamAccess.list);
            pManager.AddNumberParameter ("Curve Radius", "R", "Supply one value or a list of values equal to the number of curves supplied", GH_ParamAccess.list);
            pManager.AddGenericParameter ("Settings", "S", "Settings for converting different geometry types to and from volumes", GH_ParamAccess.item);
        }

        /// <summary>
        /// Registers all the output parameters for this component.
        /// </summary>
        protected override void RegisterOutputParams (GH_Component.GH_OutputParamManager pManager) {
            pManager.AddGenericParameter ("Volume", "V", "Volume geometry", GH_ParamAccess.item);
        }

        /// <summary>
        /// This is the method that actually does the work.
        /// </summary>
        /// <param name="DA">The DA object is used to retrieve from inputs and store in outputs.</param>
        protected override System.Func<System.Threading.CancellationToken, DendroVolume> Prepare (IGH_DataAccess DA) {
            List<Curve> vCurves = new List<Curve> ();
            List<double> vRadius = new List<double> ();
            DendroSettings vSettings = null;

            if (!DA.GetDataList (0, vCurves)) return null;
            if (!DA.GetDataList (1, vRadius)) return null;
            if (!DA.GetData (2, ref vSettings)) return null;

            if (vSettings == null) return null;
            double dx = vSettings.Normalized ().VoxelSize;
            if (vRadius.Exists (r => r < 1.5 * dx || r > 100 * dx))
                AddRuntimeMessage (GH_RuntimeMessageLevel.Warning, "OpenVDB skips particles outside 1.5 to 100 voxels in radius.");
            if (!DendroVolume.SampleCurves (vCurves, vRadius, vSettings, out var points, out var radii)) {
                AddRuntimeMessage (GH_RuntimeMessageLevel.Error, "Invalid curve samples or radii.");
                return null;
            }
            return Points (points, radii, vSettings);
        }

        /// <summary>
        /// Provides an Icon for the component.
        /// </summary>
        protected override System.Drawing.Bitmap Icon {
            get {
                return DendroGH.Properties.Resources.ico_curve_vox;
            }
        }

        /// <summary>
        /// Gets the unique ID for this component. Do not change this ID after release.
        /// </summary>
        public override Guid ComponentGuid {
            get { return new Guid ("5d75d6c9-f24d-4f1e-a77c-984ea78dd5b0"); }
        }
    }
}
