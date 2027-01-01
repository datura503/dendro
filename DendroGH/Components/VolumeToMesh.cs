using System;
using System.Collections.Generic;
using Grasshopper.Kernel;
using Rhino.Geometry;

namespace DendroGH {
    public class VolumeToMesh : GH_Component {
        /// <summary>
        /// Initializes a new instance of the VolumeToMesh class.
        /// </summary>
        public VolumeToMesh () : base ("Volume to Mesh", "mVolume",
            "Create a mesh that approximates volume geometry",
            DendroGHInfo.Label, "Convert") { }

        /// <summary>
        /// Registers all the input parameters for this component.
        /// </summary>
        protected override void RegisterInputParams (GH_Component.GH_InputParamManager pManager) {
            pManager.AddGenericParameter ("Volume", "V", "Volume geometry", GH_ParamAccess.item);
            pManager.AddGenericParameter ("Volume Settings", "S", "Global Volume Settings to be used", GH_ParamAccess.item);
            pManager.AddBooleanParameter ("Repair / Clean", "R", "Repair normals and remove degenerate faces and tiny disconnected shells", GH_ParamAccess.item, false);
        }

        /// <summary>
        /// Registers all the output parameters for this component.
        /// </summary>
        protected override void RegisterOutputParams (GH_Component.GH_OutputParamManager pManager) {
            pManager.AddMeshParameter ("Mesh", "M", "Mesh conversion of volume", GH_ParamAccess.item);
        }

        /// <summary>
        /// This is the method that actually does the work.
        /// </summary>
        /// <param name="DA">The DA object is used to retrieve from inputs and store in outputs.</param>
        protected override void SolveInstance (IGH_DataAccess DA) {
            DendroVolume mVolume = null;
            DendroSettings vSettings = null;
            bool repair = false;

            if (!DA.GetData (0, ref mVolume)) return;
            if (!DA.GetData (1, ref vSettings)) return;
            DA.GetData (2, ref repair);

            if (mVolume == null || vSettings == null || !mVolume.IsValid) {
                AddRuntimeMessage (GH_RuntimeMessageLevel.Error, "Volume or Volume Settings is not valid");
                return;
            }

            int removed = 0;
            Mesh output = repair ? mVolume.CreateRepairedMesh (vSettings, out removed) : mVolume.CreateMesh (vSettings);
            if (output.Faces.Count == 0) {
                output.Dispose ();
                AddRuntimeMessage (GH_RuntimeMessageLevel.Warning, "No surface at this isovalue. Check the bandwidth and model units.");
                return;
            }
            if (removed > 0) AddRuntimeMessage (GH_RuntimeMessageLevel.Remark, $"Removed {removed} faces.");
            if (!DA.SetData (0, output)) output.Dispose ();
        }
        /// <summary>
        /// Provides an Icon for the component.
        /// </summary>
        protected override System.Drawing.Bitmap Icon {
            get {
                return DendroGH.Properties.Resources.ico_vox_mesh;
            }
        }

        /// <summary>
        /// Gets the unique ID for this component. Do not change this ID after release.
        /// </summary>
        public override Guid ComponentGuid {
            get { return new Guid ("858d89ff-5854-4e5f-aeb2-0e43e580835e"); }
        }
    }
}
