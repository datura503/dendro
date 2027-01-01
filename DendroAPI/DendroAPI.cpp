// DendroAPI.cpp : Defines the exported functions for the DLL application.
//
#include "stdafx.h"
#include "DendroAPI.h"
#include "DendroGrid.h"

#include"DendroParticle.h"
#include <tbb/task_arena.h>
#include <openvdb/util/Util.h>
#include <vector>
#include <cmath>
#include <cstdlib>
#include <mutex>

namespace {
thread_local bool serial=false;
thread_local bool allocationFailed=false;
tbb::task_arena& workers() {
    static tbb::task_arena shared(std::max(1,tbb::this_task_arena::max_concurrency()/2));
    static tbb::task_arena single(1);
    return serial ? single : shared;
}
std::once_flag gOpenVdbInit;
void EnsureOpenVdbInitialized () {
	std::call_once (gOpenVdbInit, [] { openvdb::initialize (); });
}
}

// grid class constructors
void DendroSerial(bool value) { serial=value; allocationFailed=false; }
bool DendroAllocationFailed() {return allocationFailed;}
DENDRO_API DendroGrid* DendroCreate()
{
	try {EnsureOpenVdbInitialized(); return new DendroGrid();}
    catch(const std::bad_alloc&) {allocationFailed=true;return nullptr;} catch(...) {return nullptr;}
}

DENDRO_API void DendroDelete(DendroGrid * grid)
{
	if (grid != NULL) {
		delete grid;
		grid = NULL;
	}
}

DENDRO_API DendroGrid* DendroDuplicate(DendroGrid * grid)
{
	if (grid == nullptr) return nullptr;
	try {return grid->Valid() ? new DendroGrid(grid) : nullptr;}
    catch(const std::bad_alloc&) {allocationFailed=true;return nullptr;} catch(...) {return nullptr;}
}

DENDRO_API bool DendroIsValidGrid(DendroGrid* grid)
{
	if (grid == nullptr || !grid->Grid()) return false;
	try {return grid->Valid();} catch(...) {return false;}
}

DENDRO_API bool DendroRead(DendroGrid * grid, const char * filename)
{
	if (grid == nullptr || filename == nullptr || filename[0] == '\0') return false;
	return grid->Read(filename);
}

DENDRO_API bool DendroWrite(DendroGrid * grid, const char * filename)
{
	if (!DendroIsValidGrid(grid) || filename == nullptr || filename[0] == '\0') return false;
	return grid->Write(filename);
}


// grid conversion methods
DENDRO_API bool DendroFromPoints(DendroGrid * grid, double *vPoints, int pCount, double *vRadius, int rCount, double voxelSize, double bandwidth)
{
    return DendroPointsCancelable(grid,vPoints,pCount,vRadius,rCount,voxelSize,bandwidth,nullptr);
}
bool DendroPointsCancelable(DendroGrid * grid, double *vPoints, int pCount, double *vRadius, int rCount, double voxelSize, double bandwidth,int (*cancel)())
{
	if (grid == nullptr || vPoints == nullptr || vRadius == nullptr || pCount <= 0 || pCount % 3 != 0 || rCount <= 0 || (rCount != 1 && rCount != pCount / 3) || !std::isfinite(voxelSize) || !std::isfinite(bandwidth) || voxelSize <= 0.0 || bandwidth <= 0.0) return false;
	for (int i = 0; i < pCount; ++i) if (!std::isfinite(vPoints[i])) return false;
	for (int i = 0; i < rCount; ++i) if (!std::isfinite(vRadius[i]) || vRadius[i] <= 0.0) return false;
    try {
        openvdb::Vec3d offset(0);
        for(int j=0;j<3;++j) if(std::abs(vPoints[j]/voxelSize)>100000) offset[j]=std::round(vPoints[j]/voxelSize)*voxelSize;
        for(int i=0;i<pCount;++i) if(!(std::abs((vPoints[i]-offset[i%3])/voxelSize)<1e9)) return false;
        if(bandwidth<1 || bandwidth>INT_MAX/4 || voxelSize*bandwidth>=FLT_MAX || float(voxelSize)==0) return false;
        return workers().execute([&]{return grid->CreateFromPoints({vPoints,vRadius,size_t(pCount/3),rCount==1,offset,cancel},voxelSize,bandwidth);});
    } catch(const std::bad_alloc&) {allocationFailed=true;return false;} catch(...) {return false;}
}

template<class T> static bool fromMesh(DendroGrid* grid,const T* p,int n,const int* f,int m,double dx,double band) try {
    if(!grid || !p || !f || n<9 || n%3 || m<3 || m%3 || !(float(dx)>0 && band>=1 && band<INT_MAX/4 && dx*band<FLT_MAX)) return false;
    openvdb::Vec3d origin(0);
    for(int j=0;j<3;++j) if(std::abs(p[j]/dx)>100000) origin[j]=std::round(p[j]/dx)*dx;
    std::vector<openvdb::Vec3d> vertices;
    std::vector<openvdb::Vec3I> faces;
    vertices.reserve(n/3); faces.reserve(m/3);
    for(int i=0;i<n;i+=3){
        auto v=(openvdb::Vec3d(p[i],p[i+1],p[i+2])-origin)/dx;
        if(!(v.lengthSqr()<1e18)) return false;
        vertices.push_back(v);
    }
    for(int i=0;i<m;i+=3){
        int a=f[i],b=f[i+1],c=f[i+2];
        if(a<0 || b<0 || c<0 || a>=n/3 || b>=n/3 || c>=n/3) return false;
        if((vertices[b]-vertices[a]).cross(vertices[c]-vertices[a]).lengthSqr()==0) return false;
        faces.emplace_back(a,b,c);
    }
    return grid->CreateFromMesh(vertices,faces,dx,band,origin);
} catch(...) {return false;}
bool DendroFromMesh(DendroGrid* g,float* p,int n,int* f,int m,double dx,double band){return fromMesh(g,p,n,f,m,dx,band);}
bool DendroFromMesh64(DendroGrid* g,const double* p,int n,const int* f,int m,double dx,double band){return fromMesh(g,p,n,f,m,dx,band);}
bool DendroMeshSize(DendroGrid* g,double iso,double adapt,int* n,int* m) try {
    if(!n || !m) return false;
    *n=*m=0;
    if(!g) return false;
    g->UpdateDisplay(iso,adapt);
    *n=g->GetVertexCount()/3; *m=g->GetFaceCount()/4;
    return *n>0 && *m>0;
} catch(...) {if(g) g->ClearMesh(); return false;}
bool DendroCopyMesh(DendroGrid* g,double* v,int n,int* f,int m){return g && g->CopyMesh(v,n,f,m);}
void DendroClearMesh(DendroGrid* g){if(g) g->ClearMesh();}
// grid render methods
DENDRO_API void DendroToMesh(DendroGrid * grid)
{
	int n,m; DendroMeshSize(grid,0,0,&n,&m);
}

DENDRO_API void DendroToMeshSettings(DendroGrid * grid, double isovalue, double adaptivity)
{
	int n,m; DendroMeshSize(grid,isovalue,adaptivity,&n,&m);
}

DENDRO_API float* DendroVertexBuffer(DendroGrid * grid, int * size)
{
	if (size == nullptr) return nullptr;
	*size = 0;
	if (grid == nullptr) return nullptr;
	float *verticeArray = grid->GetMeshVertices();

	if(verticeArray) *size = grid->GetVertexCount();

	return verticeArray;
}

DENDRO_API int * DendroFaceBuffer(DendroGrid * grid, int * size)
{
	if (size == nullptr) return nullptr;
	*size = 0;
	if (grid == nullptr) return nullptr;
	int *faceArray = grid->GetMeshFaces();

	if(faceArray) *size = grid->GetFaceCount();

	return faceArray;
}


DENDRO_API void DendroFreeBuffer(void* buffer)
{
	std::free(buffer);
}

// grid transformation methods
DENDRO_API bool DendroTransform(DendroGrid *grid, double *matrix, int mCount)
{
	if (grid == nullptr || matrix == nullptr || mCount != 16) {
		return false;
	}
	for (int i = 0; i < 16; ++i) if (!std::isfinite(matrix[i])) return false;

	openvdb::math::Mat4d xform = openvdb::math::Mat4d(matrix[0], matrix[1], matrix[2], matrix[3],
		matrix[4], matrix[5], matrix[6], matrix[7],
		matrix[8], matrix[9], matrix[10], matrix[11],
		matrix[12], matrix[13], matrix[14], matrix[15]);

    try {
        if(!grid->Valid() || matrix[12]!=0 || matrix[13]!=0 || matrix[14]!=0 || matrix[15]!=1 || xform.det()==0) return false;
        grid->Transform(xform.transpose());
        return grid->Valid();
    } catch(...) {return false;}
}
int DendroCsgStatus(DendroGrid* g,DendroGrid* rhs,int op,bool prune) try {
    if(!g || !rhs || !g->Valid() || !rhs->Valid() || op<0 || op>2) return -1;
    workers().execute([&]{g->Boolean(*rhs,op,prune);});
    if(g->Valid()) return 1;
    return op && g->EmptyResult() ? 0 : -2;
} catch(const std::bad_alloc&) {return -3;} catch(...) {return -2;}
bool DendroCsg(DendroGrid* g,DendroGrid* rhs,int op,bool prune) {
    return DendroCsgStatus(g,rhs,op,prune)==1;
}
void DendroUnion(DendroGrid* g,DendroGrid* r){DendroCsg(g,r,0,true);}
void DendroDifference(DendroGrid* g,DendroGrid* r){DendroCsg(g,r,1,true);}
void DendroIntersection(DendroGrid* g,DendroGrid* r){DendroCsg(g,r,2,true);}
template<class F> static void applyFilter(DendroGrid* g,F fn) noexcept {
    if(!DendroIsValidGrid(g)) return;
    g->Changed();
    try {workers().execute(fn);}
    catch(const std::bad_alloc&) {allocationFailed=true;g->Grid()->clear();}
    catch(...) {g->Grid()->clear();}
}
static bool maskOK(DendroGrid* mask,double lo,double hi){
    return DendroIsValidGrid(mask) && std::isfinite(float(lo)) && std::isfinite(float(hi)) && float(lo)<float(hi);
}
void DendroOffset(DendroGrid * grid, double amount) {
    if(std::isfinite(float(amount))) applyFilter(grid,[&]{grid->Offset(amount);});
}
void DendroOffsetMask(DendroGrid * grid, double amount, DendroGrid * mask, double min, double max, bool invert) {
    if(std::isfinite(float(amount)) && mask!=grid && maskOK(mask,min,max)) applyFilter(grid,[&]{grid->Offset(amount, *mask, min, max, invert);});
}
void DendroSmooth(DendroGrid * grid, int type, int iterations, int width) {
    if(type>=0 && type<=3 && iterations>0 && width>0 && width<INT_MAX/2) applyFilter(grid,[&]{grid->Smooth(type, iterations, width);});
}
void DendroSmoothMask(DendroGrid * grid, int type, int iterations, int width, DendroGrid * mask, double min, double max, bool invert) {
    if(type>=0 && type<=3 && iterations>0 && width>0 && width<INT_MAX/2 && mask!=grid && maskOK(mask,min,max)) applyFilter(grid,[&]{grid->Smooth(type, iterations, width, *mask, min, max, invert);});
}
void DendroBlend(DendroGrid * bGrid, DendroGrid * eGrid, double bPosition, double bEnd) {
    if(DendroIsValidGrid(eGrid) && eGrid!=bGrid && bPosition>=0 && bPosition<=1 && bEnd>0 && std::isfinite(float(bEnd))) applyFilter(bGrid,[&]{bGrid->Blend(*eGrid, bPosition, bEnd);});
}
void DendroBlendMask(DendroGrid * bGrid, DendroGrid * eGrid, double bPosition, double bEnd, DendroGrid * mask, double min, double max, bool invert) {
    if(DendroIsValidGrid(eGrid) && eGrid!=bGrid && bPosition>=0 && bPosition<=1 && bEnd>0 && std::isfinite(float(bEnd)) && mask!=bGrid && maskOK(mask,min,max)) applyFilter(bGrid,[&]{bGrid->Blend(*eGrid, bPosition, bEnd, *mask, min, max, invert);});
}
// volume utilities
long long DendroBytes(DendroGrid* g) try {return g && g->Grid() ? g->Grid()->memUsage() : 0;} catch(...) {return 0;}
bool DendroPreviewSize(DendroGrid* g,int* n,int* m) try {
    if(!g || !n || !m) return false;
    g->UpdateDisplay(0,0,true);
    *n=g->GetVertexCount()/3; *m=g->GetFaceCount()/4;
    return *n>0 && *m>0;
} catch(...) {return false;}
bool DendroClosest64(DendroGrid* g,double* xyz,int count) try {
    if(!xyz || count<=0 || count>INT_MAX/3 || !DendroIsValidGrid(g)) return false;
    std::vector<openvdb::Vec3R> points;
    std::vector<float> distances;
    points.reserve(count);
    for(int i=0;i<3*count;i+=3){
        if(!std::isfinite(xyz[i]) || !std::isfinite(xyz[i+1]) || !std::isfinite(xyz[i+2])) return false;
        points.emplace_back(xyz[i],xyz[i+1],xyz[i+2]);
    }
    g->ClosestPoint(points,distances);
    if(points.size()!=count) return false;
    for(const auto& p:points) for(int j=0;j<3;++j) *xyz++=p[j];
    return true;
} catch(...) {return false;}
DENDRO_API float* DendroClosestPoint(DendroGrid* grid, float* vPoints, int vCount, int* rSize)
try {
	if (rSize == nullptr) return nullptr;
	*rSize = 0;
	if (grid == nullptr || !grid->Grid() || vPoints == nullptr || vCount <= 0 || vCount % 3 != 0) return nullptr;
	for (int i = 0; i < vCount; ++i) if (!std::isfinite(vPoints[i])) return nullptr;
	std::vector<openvdb::Vec3R> points;
	std::vector<float> distances;

	int i = 0;
	while (i < vCount) {

		openvdb::Vec3R vertex(vPoints[i], vPoints[i + 1], vPoints[i + 2]);

		points.push_back(vertex);

		i += 3;
	}

	if(!grid->Valid()) return nullptr;
	grid->ClosestPoint(points, distances);
	if(points.empty()) return nullptr;

	*rSize = points.size() * 3;

	float* pArray = reinterpret_cast<float*>(std::malloc(*rSize * sizeof(float)));
	if (pArray == nullptr) { *rSize = 0; return nullptr; }

	i = 0;
	for (auto it = points.begin(); it != points.end(); ++it) {
		pArray[i] = it->x();
		pArray[i + 1] = it->y();
		pArray[i + 2] = it->z();
		i += 3;
	}

	return pArray;
} catch(...) { if(rSize) *rSize=0; return nullptr; }
