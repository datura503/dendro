#pragma once
#include <openvdb/openvdb.h>

// Borrow the pinned arrays only during synchronous rasterization.
struct DendroParticle {
    using PosType=openvdb::Vec3R;
    const double *xyz, *radii;
    size_t count;
    bool uniform;
    openvdb::Vec3d origin;
    int (*cancel)();
    size_t size() const { return count; }
    void getPos(size_t i, PosType& p) const { p=PosType(xyz[3*i],xyz[3*i+1],xyz[3*i+2]); }
    void getPosRad(size_t i, PosType& p, double& r) const {
        getPos(i,p);
        r=radii[uniform ? 0 : i];
    }
};
