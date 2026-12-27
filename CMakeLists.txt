cmake_minimum_required(VERSION 3.25)
project(SunfleckSamples LANGUAGES C CXX)
include(CTest)
find_package(Sunfleck 1.3.1 CONFIG REQUIRED)

add_subdirectory(counter)
add_subdirectory(mvvm-cpp)
add_subdirectory(showcase)
