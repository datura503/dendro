cmake_minimum_required(VERSION 3.24)
project(DendroAPI LANGUAGES CXX)

set(CMAKE_CXX_STANDARD 17)
set(CMAKE_CXX_STANDARD_REQUIRED ON)

# Prefer the installed package config, but accept OpenVDB 13.x installations
# that ship the supported FindOpenVDB module without a generated Config file.
find_package(OpenVDB 13.2.0 EXACT CONFIG QUIET)
if(NOT OpenVDB_FOUND)
    find_path(DENDRO_VDB_MODULE FindOpenVDB.cmake PATH_SUFFIXES share/openvdb lib/cmake/OpenVDB)
    if(DENDRO_VDB_MODULE)
        list(APPEND CMAKE_MODULE_PATH "${DENDRO_VDB_MODULE}")
    endif()
    find_package(OpenVDB 13.2.0 EXACT REQUIRED MODULE)
endif()

add_library(DendroAPI SHARED
    DendroAPI.cpp
    DendroGrid.cpp
    dllmain.cpp
    stdafx.cpp
)

target_compile_definitions(DendroAPI PRIVATE
    _USE_MATH_DEFINES
    NOMINMAX
    DENDROAPI_EXPORTS
)

target_link_libraries(DendroAPI PRIVATE OpenVDB::openvdb)
if(MSVC)
    target_compile_options(DendroAPI PRIVATE /bigobj /utf-8)
endif()
