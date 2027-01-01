#pragma once

#ifndef __DENDROMESH_H__
#define __DENDROMESH_H__

#include <openvdb/openvdb.h>
#include <vector>

class DendroMesh {

public:

	DendroMesh();
	~DendroMesh();

	DendroMesh Duplicate();

	bool IsValid() const;

	const std::vector<openvdb::Vec3s>& Vertices() const;
	const std::vector<openvdb::Vec4I>& Faces() const;

	void AddVertice(openvdb::Vec3s v);
	void AddVertice(const std::vector<openvdb::Vec3s>& v);

	void AddFace(openvdb::Vec4I f);
	void AddFace(const std::vector<openvdb::Vec4I>& f);

	void Clear();
	void Reserve(size_t vertices, size_t faces);

private:
	std::vector<openvdb::Vec3s> mVertices;
	std::vector<openvdb::Vec4I> mFaces;
};

#endif // __DENDROMESH_H__
