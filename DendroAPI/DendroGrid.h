#pragma once

#ifndef __DENDROGRID_H__
#define __DENDROGRID_H__

#include "DendroParticle.h"
#include <openvdb/tools/VolumeToSpheres.h>
#include <mutex>

#define IMATH_HALF_NO_LOOKUP_TABLE

#include <openvdb/openvdb.h>
#include <vector>
#include <string>

class DendroGrid
{
public:
	DendroGrid();
	DendroGrid(DendroGrid * grid);
	~DendroGrid();

	openvdb::FloatGrid::Ptr Grid() const;

	bool Read(const char *vFile);
	bool Write(const char *vFile);

	bool CreateFromMesh(const std::vector<openvdb::Vec3d>&, const std::vector<openvdb::Vec3I>&, double, double, openvdb::Vec3d);
	bool Valid() const;
    bool EmptyResult() const { return valid==2; }
	void Changed();
	bool CreateFromPoints(const DendroParticle& vPoints, double voxelSize, double bandwidth);

	void Transform(openvdb::math::Mat4d xform);

	void Boolean(const DendroGrid&, int, bool);

	void Offset(double amount);
	void Offset(double amount, const DendroGrid& vMask, double min, double max, bool invert);

	void Smooth(int type, int iterations, int width);
	void Smooth(int type, int iterations, int width, const DendroGrid& vMask, double min, double max, bool invert);

	void Blend(const DendroGrid& bGrid, double bPosition, double bEnd);
	void Blend(const DendroGrid& bGrid, double bPosition, double bEnd, const DendroGrid& vMask, double min, double max, bool invert);

	void ClosestPoint(std::vector<openvdb::Vec3R>& points, std::vector<float>& distances);

	void UpdateDisplay(double isovalue=0, double adaptivity=0, bool preview=false);
	void ClearMesh();
	bool CopyMesh(double*,int,int*,int);

	float * GetMeshVertices();
	int * GetMeshFaces();
	int GetVertexCount();
	int GetFaceCount();

private:
	openvdb::FloatGrid::Ptr mGrid;
	std::vector<openvdb::Vec3s> points;
	std::vector<openvdb::Vec3I> triangles;
	std::vector<openvdb::Vec4I> quads;
	openvdb::Vec3d origin{0.0};
	mutable std::mutex cacheLock;
	mutable openvdb::FloatGrid::Ptr aligned;
	openvdb::tools::ClosestSurfacePoint<openvdb::FloatGrid>::Ptr closest;
	mutable int valid = -1;
};

#endif // __DENDROGRID_H__
