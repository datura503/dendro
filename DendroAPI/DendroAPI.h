#pragma once
#pragma once

#ifndef __DENDROAPI_H__
#define __DENDROAPI_H__

class DendroGrid;

#ifdef _WIN32
#ifdef DENDROAPI_EXPORTS
#define DENDRO_API __declspec(dllexport)
#else
#define DENDRO_API __declspec(dllimport)
#endif
#else
#define DENDRO_API
#endif

#ifdef __cplusplus
extern "C" {
#endif
	// ovdb volume class constructors
	extern DENDRO_API DendroGrid* DendroCreate();
	extern DENDRO_API void DendroDelete(DendroGrid* grid);
	extern DENDRO_API DendroGrid* DendroDuplicate(DendroGrid * grid);
	extern DENDRO_API bool DendroIsValidGrid(DendroGrid * grid);

	extern DENDRO_API bool DendroRead(DendroGrid * grid, const char * filename);
	extern DENDRO_API bool DendroWrite(DendroGrid * grid, const char * filename);

	// volume conversion methods
    extern DENDRO_API bool DendroPointsCancelable(DendroGrid*,double*,int,double*,int,double,double,int(*)());
    extern DENDRO_API bool DendroClosest64(DendroGrid*,double*,int);
    extern DENDRO_API bool DendroPreviewSize(DendroGrid*,int*,int*);
    extern DENDRO_API long long DendroBytes(DendroGrid*);
	extern DENDRO_API bool DendroFromPoints(DendroGrid * grid, double *vPoints, int pCount, double *vRadius, int rCount, double voxelSize, double bandwidth);
	extern DENDRO_API bool DendroFromMesh(DendroGrid * grid, float* vPoints, int vCount, int * vFaces, int fCount, double voxelSize, double bandwidth);

	// volume render methods
	extern DENDRO_API bool DendroFromMesh64(DendroGrid*, const double*, int, const int*, int, double, double);
	extern DENDRO_API bool DendroMeshSize(DendroGrid*, double, double, int*, int*);
	extern DENDRO_API bool DendroCopyMesh(DendroGrid*, double*, int, int*, int);
	extern DENDRO_API void DendroClearMesh(DendroGrid*);
	extern DENDRO_API bool DendroCsg(DendroGrid*, DendroGrid*, int, bool);
    extern DENDRO_API int DendroCsgStatus(DendroGrid*, DendroGrid*, int, bool);
    extern DENDRO_API void DendroSerial(bool);
    extern DENDRO_API bool DendroAllocationFailed();
	extern DENDRO_API void DendroToMesh(DendroGrid * grid);
	extern DENDRO_API void DendroToMeshSettings(DendroGrid * grid, double isovalue, double adaptivity);

	extern DENDRO_API float* DendroVertexBuffer(DendroGrid * grid, int* size);
	extern DENDRO_API int* DendroFaceBuffer(DendroGrid * grid, int* size);
	extern DENDRO_API void DendroFreeBuffer(void* buffer);

	// volume transformation methods
	extern DENDRO_API bool DendroTransform(DendroGrid * grid, double* matrix, int mCount);

	// volume csg methods
	extern DENDRO_API void DendroUnion(DendroGrid * grid, DendroGrid * csgGrid);
	extern DENDRO_API void DendroDifference(DendroGrid * grid, DendroGrid * csgGrid);
	extern DENDRO_API void DendroIntersection(DendroGrid * grid, DendroGrid * csgGrid);

	// volume filter methods
	extern DENDRO_API void DendroOffset(DendroGrid * grid, double amount);
	extern DENDRO_API void DendroOffsetMask(DendroGrid * grid, double amount, DendroGrid * mask, double min, double max, bool invert);
	extern DENDRO_API void DendroSmooth(DendroGrid * grid, int type, int iterations, int width);
	extern DENDRO_API void DendroSmoothMask(DendroGrid * grid, int type, int iterations, int width, DendroGrid * mask, double min, double max, bool invert);
	extern DENDRO_API void DendroBlend(DendroGrid * bGrid, DendroGrid * eGrid, double bPosition, double bEnd);
	extern DENDRO_API void DendroBlendMask(DendroGrid * bGrid, DendroGrid * eGrid, double bPosition, double bEnd, DendroGrid * mask, double min, double max, bool invert);

	// utilities and analysis
	extern DENDRO_API float* DendroClosestPoint(DendroGrid* grid, float* vPoints, int vCount, int* rSize);

#ifdef __cplusplus
}
#endif

#endif // __DENDROAPI_H__
