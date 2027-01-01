#include "stdafx.h"
#include "DendroGrid.h"
#include <algorithm>
#include <tbb/task_arena.h>

namespace {
size_t AdaptiveGrainSize (const openvdb::FloatGrid& grid) {
	const size_t leaves = grid.tree().leafCount ();
	const size_t workers = std::max(1, tbb::this_task_arena::max_concurrency());
	return std::clamp<size_t>(leaves / (workers * 8), 1, 64);
}

bool SameTransform (const openvdb::FloatGrid& a, const openvdb::FloatGrid& b) {
	return a.transform() == b.transform();
}

bool ActiveBoundsDisjoint (const openvdb::FloatGrid& a, const openvdb::FloatGrid& b) {
    auto padded = [](const openvdb::FloatGrid& g) {
        auto bounds=g.transform().indexToWorld(g.evalActiveVoxelBoundingBox());
        bounds.expand(g.background()+2*g.voxelSize()[0]);
        return bounds;
    };
    const auto x=padded(a), y=padded(b);
    for(int i=0;i<3;i++) if(!std::isfinite(x.min()[i]) || !std::isfinite(x.max()[i]) ||
        !std::isfinite(y.min()[i]) || !std::isfinite(y.max()[i])) return false;
    return !x.hasOverlap(y);
}
}

#include <openvdb/tools/VolumeToMesh.h>
#include <openvdb/tools/MeshToVolume.h>
#include <openvdb/tools/Composite.h>
#include <openvdb/tools/LevelSetFilter.h>
#include <openvdb/tools/LevelSetMorph.h>
#include <openvdb/tools/LevelSetRebuild.h>
#include <openvdb/tools/Interpolation.h>
#include <openvdb/tools/ParticlesToLevelSet.h>
#include <openvdb/Types.h>
#include <openvdb/tools/VolumeToSpheres.h>

#include <cmath>
#include <cstdlib>

DendroGrid::DendroGrid()
{
}

DendroGrid::DendroGrid(DendroGrid * grid)
{
	mGrid = grid->Grid()->deepCopy();
}

DendroGrid::~DendroGrid()
{
}

openvdb::FloatGrid::Ptr DendroGrid::Grid() const
{
	return mGrid;
}

bool DendroGrid::Read(const char * vFile)
{
	if (vFile == nullptr || vFile[0] == '\0') return false;
	try {
		openvdb::io::File file(vFile);
		file.open(false);
		openvdb::io::File::NameIterator nameIter = file.beginName();
		if (nameIter == file.endName()) {
			file.close();
			return false;
		}
		auto loaded = openvdb::gridPtrCast<openvdb::FloatGrid>(file.readGrid(nameIter.gridName()));
		file.close();
		if (!loaded) return false;
        if(loaded->getGridClass()!=openvdb::GRID_LEVEL_SET) return false;
        if(loaded->background()<0) {
            for(auto it=loaded->beginValueAll();it;++it) {
                const bool active=it.isValueOn();
                it.setValue(-*it);
                it.setActiveState(active);
            }
            loaded->tree().root().setBackground(-loaded->background(),false);
        }
		mGrid = loaded;
		Changed();
		return Valid();
	} catch (...) {
		return false;
	}
}

bool DendroGrid::Write(const char * vFile)
{
	if (vFile == nullptr || vFile[0] == '\0' || !mGrid) return false;
	try {
		openvdb::GridPtrVec grids;
		grids.push_back(mGrid);
		openvdb::io::File file(vFile);
		file.write(grids);
		file.close();
		return true;
	} catch (...) {
		return false;
	}
}

void DendroGrid::ClearMesh() {
    decltype(points)().swap(points);
    decltype(triangles)().swap(triangles);
    decltype(quads)().swap(quads);
}
void DendroGrid::Changed() {
    ClearMesh(); closest.reset(); aligned.reset(); valid=-1;
}
bool DendroGrid::Valid() const {
    std::lock_guard<std::mutex> lock(cacheLock);
    if(valid>=0) return valid==1;
    valid=0;
    if(!mGrid || mGrid->getGridClass()!=openvdb::GRID_LEVEL_SET || !mGrid->hasUniformVoxels() ||
        !std::isfinite(mGrid->background()) || mGrid->background()<=0) return false;
    const double dx=mGrid->voxelSize()[0], band=mGrid->background();
    if(!mGrid->transform().isLinear() || !std::isfinite(dx) || dx<=0 || band<dx*.9999) return false;
    bool negative=false;
    bool crossing=false;
    auto acc=mGrid->getConstAccessor();
    for(auto it=mGrid->cbeginValueAll(); it; ++it) {
        const float v=*it;
        if(!std::isfinite(v)) return false;
        negative |= v<0;
        if(crossing || !it.isValueOn() || !it.isVoxelValue() || std::abs(v)>dx*1.01) continue;
        const auto p=it.getCoord();
        for(int axis=0;axis<3 && !crossing;++axis) for(int step : {-1,1}) {
            auto q=p;
            if((step<0 && q[axis]==INT_MIN) || (step>0 && q[axis]==INT_MAX)) continue;
            q[axis]+=step;
            const double w=acc.getValue(q);
            if((v<0)!=(w<0)) {crossing=true;break;}
        }
    }
    valid=crossing ? 1 : negative ? 0 : 2;
    return crossing;
}
bool DendroGrid::CreateFromMesh(const std::vector<openvdb::Vec3d>& v,const std::vector<openvdb::Vec3I>& f,double dx,double band,openvdb::Vec3d offset) {
    auto t=openvdb::math::Transform::createLinearTransform(dx);
    t->postTranslate(offset);
    openvdb::tools::QuadAndTriangleDataAdapter<openvdb::Vec3d,openvdb::Vec3I> mesh(v,f);
    mGrid=openvdb::tools::meshToVolume<openvdb::FloatGrid>(mesh,*t,float(band),float(band));
    Changed(); return Valid();
}
bool DendroGrid::CreateFromPoints(const DendroParticle& particles,double dx,double band) {
    mGrid=openvdb::createLevelSet<openvdb::FloatGrid>(dx,band);
    mGrid->transform().postTranslate(particles.origin);
    struct Interrupt {
        int (*cancel)();
        void start(const char* = nullptr) {}
        void end() {}
        bool wasInterrupted(int = -1) const {return cancel && cancel();}
    } interrupt{particles.cancel};
    openvdb::tools::ParticlesToLevelSet<openvdb::FloatGrid,void,Interrupt> raster(*mGrid,&interrupt);
    const size_t threads=std::max(1,tbb::this_task_arena::max_concurrency());
    raster.setGrainSize(int(std::clamp<size_t>(particles.count/(threads*1024),1,16)));
    Changed();
    if(particles.cancel && particles.cancel()) return false;
    raster.rasterizeSpheres(particles);
    raster.finalize();
    if(particles.cancel && particles.cancel()){mGrid->clear(); return false;}
    Changed(); return Valid();
}
static openvdb::FloatGrid::Ptr rebuild(const openvdb::FloatGrid& source, const openvdb::math::Transform& target, float band) {
    const auto offset=target.indexToWorld(openvdb::Vec3d(0));
    auto src=source.transform().copy(), dst=target.copy();
    src->postTranslate(-offset); dst->postTranslate(-offset);
    auto view=source.copyReplacingTransform(src);
    auto result=openvdb::tools::levelSetRebuild(*view,0.f,band,dst.get());
    if(!result || result->empty()) throw std::runtime_error("No level set after resampling");
    result->setTransform(target.copy());
    return result;
}
void DendroGrid::Transform(openvdb::math::Mat4d matrix) {
    const double dx=mGrid->voxelSize()[0];
    auto source=mGrid->copy();
    source->setTransform(mGrid->transform().copy());
    source->transform().postMult(matrix);
    if(source->hasUniformVoxels() && std::abs(source->voxelSize()[0]-dx)<1e-10*dx && matrix.det()>0)
        mGrid=source;
    else {
        auto target=openvdb::math::Transform::createLinearTransform(dx);
        target->postTranslate(source->indexToWorld(openvdb::Vec3d(0)));
        mGrid=rebuild(*source,*target,float(mGrid->background()/dx));
    }
    Changed();
}
void DendroGrid::Boolean(const DendroGrid& other,int op,bool prune) {
    auto rhs=other.Grid();
    const bool conserve=tbb::this_task_arena::max_concurrency()==1;
    if(conserve) {
        std::lock_guard<std::mutex> lock(other.cacheLock);
        other.aligned.reset();
    }
    if(op && ActiveBoundsDisjoint(*mGrid,*rhs)) {
        if(op==2) mGrid->clear();
        else if(prune) openvdb::tools::pruneLevelSet(mGrid->tree());
        Changed(); return;
    }
    openvdb::FloatGrid::Ptr scratch;
    const bool align=!SameTransform(*mGrid,*rhs) || mGrid->background()!=rhs->background();
    if(align && conserve) {
        // The private rebuild can be consumed directly without caching a second copy.
        scratch=rebuild(*rhs,mGrid->transform(),float(mGrid->background()/mGrid->voxelSize()[0]));
    } else if(align) {
        std::lock_guard<std::mutex> lock(other.cacheLock);
        auto& cache=other.aligned;
        if(!cache || !SameTransform(*mGrid,*cache) || cache->background()!=mGrid->background()) {
            float band=float(mGrid->background()/mGrid->voxelSize()[0]);
            cache=rebuild(*rhs,mGrid->transform(),band);
        }
        rhs=cache;
    }
    // The in-place OpenVDB operations consume the second tree.
    if(!scratch) scratch=rhs->deepCopy();
    Changed();
    if(op==0) openvdb::tools::csgUnion(*mGrid,*scratch,prune);
    if(op==1) openvdb::tools::csgDifference(*mGrid,*scratch,prune);
    if(op==2) openvdb::tools::csgIntersection(*mGrid,*scratch,prune);
}
void DendroGrid::Offset(double amount)
{
	// create a new filter to operate on grid with
	openvdb::tools::LevelSetFilter<openvdb::FloatGrid> filter(*mGrid);

	filter.setGrainSize(AdaptiveGrainSize (*mGrid));

	amount = amount * -1;

	// apply offset to grid of supplied amount
	filter.offset((float)amount);
}

void DendroGrid::Offset(double amount, const DendroGrid& vMask, double min, double max, bool invert)
{
	// create a new filter to operate on grid with
	openvdb::tools::LevelSetFilter<openvdb::FloatGrid> filter(*mGrid);

	filter.invertMask(invert);
	filter.setMaskRange((float)min, (float)max);
	filter.setGrainSize(AdaptiveGrainSize (*mGrid));

	// create filter mask
	const openvdb::Grid<openvdb::FloatTree>* mMask = vMask.Grid().get();

	amount = amount * -1;

	// apply offset to grid of supplied amount
	filter.offset((float)amount, mMask);
}

void DendroGrid::Smooth(int type, int iterations, int width)
{
	// create a new filter to operate on grid with
	openvdb::tools::LevelSetFilter<openvdb::FloatGrid> filter(*mGrid);
	filter.setGrainSize(AdaptiveGrainSize (*mGrid));

	// apply filter for the number iterations supplied
	for (int i = 0; i < iterations; i++) {

		// filter by desired type supplied
		switch (type) {
		case 0:
			filter.gaussian(width);
			break;
		case 1:
			filter.laplacian();
			break;
		case 2:
			filter.mean(width);
			break;
		case 3:
			filter.median(width);
			break;
		default:
			filter.laplacian();
			break;
		}
	}
}

void DendroGrid::Smooth(int type, int iterations, int width, const DendroGrid& vMask, double min, double max, bool invert)
{
	// create a new filter to operate on grid with
	openvdb::tools::LevelSetFilter<openvdb::FloatGrid> filter(*mGrid);

	filter.invertMask(invert);
	filter.setMaskRange((float)min, (float)max);
	filter.setGrainSize(AdaptiveGrainSize (*mGrid));

	// create filter mask
	const openvdb::Grid<openvdb::FloatTree>* mMask = vMask.Grid().get();

	// apply filter for the number iterations supplied
	for (int i = 0; i < iterations; i++) {

		// filter by desired type supplied
		switch (type) {
		case 0:
			filter.gaussian(width, mMask);
			break;
		case 1:
			filter.laplacian(mMask);
			break;
		case 2:
			filter.mean(width, mMask);
			break;
		case 3:
			filter.median(width, mMask);
			break;
		default:
			filter.laplacian(mMask);
			break;
		}
	}
}

void DendroGrid::Blend(const DendroGrid& bGrid, double bPosition, double bEnd)
{
	openvdb::tools::LevelSetMorphing<openvdb::FloatGrid> morph(*mGrid, *bGrid.Grid());
	morph.setSpatialScheme(openvdb::math::HJWENO5_BIAS);
	morph.setTemporalScheme(openvdb::math::TVD_RK3);
	morph.setTrackerSpatialScheme(openvdb::math::HJWENO5_BIAS);
	morph.setTrackerTemporalScheme(openvdb::math::TVD_RK2);
	morph.setGrainSize(AdaptiveGrainSize (*mGrid));

	double bStart = bPosition * bEnd;
	morph.advect(bStart, bEnd);
}

void DendroGrid::Blend(const DendroGrid& bGrid, double bPosition, double bEnd, const DendroGrid& vMask, double mMin, double mMax, bool invert)
{
	openvdb::tools::LevelSetMorphing<openvdb::FloatGrid> morph(*mGrid, *bGrid.Grid());
	morph.setSpatialScheme(openvdb::math::HJWENO5_BIAS);
	morph.setTemporalScheme(openvdb::math::TVD_RK3);
	morph.setTrackerSpatialScheme(openvdb::math::HJWENO5_BIAS);
	morph.setTrackerTemporalScheme(openvdb::math::TVD_RK2);

	morph.setAlphaMask(*vMask.Grid());
	morph.invertMask(invert);
	morph.setMaskRange((float)mMin, (float)mMax);
	morph.setGrainSize(AdaptiveGrainSize (*mGrid));

	double bStart = bPosition * bEnd;
	morph.advect(bStart, bEnd);
}

void DendroGrid::ClosestPoint(std::vector<openvdb::Vec3R>& points, std::vector<float>& distances)
{
    std::lock_guard<std::mutex> lock(cacheLock);
    auto offset=mGrid->indexToWorld(openvdb::Vec3d(0));
    if(!closest){
        auto t=mGrid->transform().copy();
        t->postTranslate(-offset);
        auto local=mGrid->copyReplacingTransform(t);
        closest=openvdb::tools::ClosestSurfacePoint<openvdb::FloatGrid>::create(*local);
    }
    for(auto& p:points) p-=offset;
    if(!closest || !closest->searchAndReplace(points,distances)) points.clear();
    for(auto& p:points) p+=offset;
}
void DendroGrid::UpdateDisplay(double iso,double adaptivity,bool preview) {
    ClearMesh();
    if(!Valid() || !(std::abs(iso)<mGrid->background()) || !(adaptivity>=0 && adaptivity<=1)) return;
    auto local=mGrid->copy();
    origin=mGrid->indexToWorld(openvdb::Vec3d(0));
    local->setTransform(mGrid->transform().copy());
    local->transform().postTranslate(-origin);
    if(preview && local->activeVoxelCount()>1000000){
        adaptivity=.35;
        if(local->activeVoxelCount()>8000000){
            auto coarse=local->transform().copy();
            coarse->preScale(2.0);
            auto reduced=openvdb::tools::levelSetRebuild(*local,0.f,3.f,coarse.get());
            if(reduced && !reduced->empty()) local=reduced;
        }
    }
    openvdb::tools::volumeToMesh(*local,points,triangles,quads,iso,adaptivity);
    // Infer the mesher's winding from the field, not the signed volume of individual cavities.
    auto access=local->getConstAccessor();
    auto sample=[&](openvdb::Vec3d p){return openvdb::tools::BoxSampler::sample(access,local->worldToIndex(p));};
    const double dx=local->voxelSize()[0];
    auto direction=[&](const auto& faces){
        int votes=0;
        for(size_t i=0;i<faces.size() && std::abs(votes)<8;i+=1+faces.size()/64){
            const auto& f=faces[i];
            openvdb::Vec3d a(points[f[0]]),b(points[f[1]]),c(points[f[2]]);
            auto normal=(b-a).cross(c-a);
            if(!normal.normalize()) continue;
            auto mid=(a+b+c)/3.;
            double diff=sample(mid+normal*(dx*.25))-sample(mid-normal*(dx*.25));
            if(std::abs(diff)>dx*.01) votes+=diff>0 ? 1 : -1;
        }
        return votes;
    };
    if(direction(quads)+direction(triangles)<0){
        for(auto& f:triangles) std::swap(f[1],f[2]);
        for(auto& f:quads) std::swap(f[1],f[3]);
    }
    if(points.size()>INT_MAX/3 || triangles.size()+quads.size()>INT_MAX/4) ClearMesh();
}
int DendroGrid::GetVertexCount(){return int(points.size()*3);}
int DendroGrid::GetFaceCount(){return int((triangles.size()+quads.size())*4);}
bool DendroGrid::CopyMesh(double* v,int n,int* f,int m){
    if(!v || !f || n<=0 || m<=0 || n!=GetVertexCount()/3 || m!=GetFaceCount()/4) return false;
    for(const auto& p:points) for(int j=0;j<3;++j) *v++=origin[j]+p[j];
    for(const auto& t:triangles){*f++=t[0]; *f++=t[1]; *f++=t[2]; *f++=t[2];}
    for(const auto& q:quads) for(int j=0;j<4;++j) *f++=q[j];
    return true;
}
float* DendroGrid::GetMeshVertices(){
    if(points.empty()) return nullptr;
    auto out=static_cast<float*>(std::malloc(GetVertexCount()*sizeof(float)));
    auto v=out;
    if(v) for(const auto& p:points) for(int j=0;j<3;++j) *v++=float(origin[j]+p[j]);
    return out;
}
int* DendroGrid::GetMeshFaces(){
    if(!GetFaceCount()) return nullptr;
    auto out=static_cast<int*>(std::malloc(GetFaceCount()*sizeof(int)));
    if(!out) return nullptr;
    auto f=out;
    for(const auto& t:triangles){*f++=-1; *f++=t[0]; *f++=t[1]; *f++=t[2];}
    for(const auto& q:quads){*f++=q[3]; *f++=q[0]; *f++=q[1]; *f++=q[2];}
    return out;
}
