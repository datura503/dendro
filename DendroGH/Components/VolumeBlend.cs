using System;
using System.Collections.Generic;
using Grasshopper.Kernel;
using Rhino.Geometry;

namespace DendroGH {
    public class VolumeBlend : VolumeTaskComponent {
        /// <summary>
        /// Initializes a new instance of the VolumeBlend class.
        /// </summary>
        public VolumeBlend() : base ("Volume Blend", "vBlend",
            "Blend between two volumes",
            DendroGHInfo.Label, "Filters") { }

        /// <summary>
        /// Registers all the input parameters for this component.
        /// </summary>
        protected override void RegisterInputParams (GH_Component.GH_InputParamManager pManager) {
            pManager.AddGenericParameter ("Volume A", "A", "First Volume", GH_ParamAccess.item);
            pManager.AddGenericParameter ("Volume B", "B", "Second Volume", GH_ParamAccess.item);
            pManager.AddNumberParameter("Parameter", "t", "Parameter of blend domain to evaluate (normalized 0-1)", GH_ParamAccess.item, 0);
            pManager.AddNumberParameter("End time", "E", "End time of evaluations", GH_ParamAccess.item, 10);
            pManager.AddGenericParameter ("Mask", "M", "(Optional) Mask for filter operations", GH_ParamAccess.item);
            pManager[4].Optional = true;
        }

        /// <summary>
        /// Registers all the output parameters for this component.
        /// </summary>
        protected override void RegisterOutputParams (GH_Component.GH_OutputParamManager pManager) {
            pManager.AddGenericParameter("Result", "R", "Morph result", GH_ParamAccess.item);
        }

        /// <summary>
        /// This is the method that actually does the work.
        /// </summary>
        /// <param name="DA">The DA object is used to retrieve from inputs and store in outputs.</param>
        protected override System.Func<System.Threading.CancellationToken, DendroVolume> Prepare (IGH_DataAccess DA) {
            DendroVolume vBegin = null;
            DendroVolume vEnd = null;
            double vParam = 0.0;
            double vTime = 0.0;
            DendroMask vMask = null;

            if (!DA.GetData (0, ref vBegin)) return null;
            if (!DA.GetData (1, ref vEnd)) return null;
            if (!DA.GetData(2, ref vParam)) return null;
            if (!DA.GetData(3, ref vTime)) return null;
            DA.GetData (4, ref vMask);
            if (vEnd == null || !vEnd.IsValid || vBegin == null || !vBegin.IsValid || (vMask != null && !vMask.IsValid)) {
                AddRuntimeMessage (GH_RuntimeMessageLevel.Error, "Invalid volume or mask.");
                return null;
            }

            return token => vMask == null ? vBegin.Blend (vEnd, vParam, vTime) : vBegin.Blend (vEnd, vParam, vTime, vMask);
        }

        /// <summary>
        /// Provides an Icon for the component.
        /// </summary>
        protected override System.Drawing.Bitmap Icon {
            get {
                return DendroGH.Properties.Resources.ico_morph;
            }
        }

        /// <summary>
        /// Gets the unique ID for this component. Do not change this ID after release.
        /// </summary>
        public override Guid ComponentGuid {
            get { return new Guid ("001791c1-b549-4282-b800-0de064a76d61"); }
        }
    }
}
