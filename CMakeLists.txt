cmake_minimum_required(VERSION 3.25)
project(SunfleckSamples LANGUAGES C CXX)
include(CTest)
find_package(Sunfleck 1.3.2 CONFIG REQUIRED)

option(SUNFLECK_SAMPLES_PORTABLE "Run outside the build tree without development source maps" OFF)

add_subdirectory(counter)
add_subdirectory(mvvm-cpp)
add_subdirectory(showcase)

install(TARGETS
  counter_c_code counter_c_fleck counter_cpp_code counter_cpp_fleck
  showcase_c_code showcase_c_fleck showcase_cpp_code showcase_cpp_fleck
  mvvm_cpp
  RUNTIME DESTINATION native)
