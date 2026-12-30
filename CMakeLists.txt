cmake_minimum_required(VERSION 3.25)
project(SunfleckSamples LANGUAGES C CXX)
include(CTest)
find_package(Sunfleck 1.3.4 CONFIG REQUIRED)
get_target_property(sdk_include Sunfleck::sunfleck INTERFACE_INCLUDE_DIRECTORIES)
if(NOT EXISTS "${sdk_include}/sunfleck/date_picker.hpp")
  message(FATAL_ERROR "Install the full Sunfleck Core 1.3.4 desktop SDK with DatePicker before building these samples.")
endif()

option(SUNFLECK_SAMPLES_PORTABLE "Run outside the build tree without development source maps" OFF)

add_subdirectory(counter)
add_subdirectory(mvvm-cpp)
add_subdirectory(showcase)

# Both languages load the same layout. Embed it in the native executable.
foreach(sample IN ITEMS form_editor desktop_interaction)
  set(layout "${CMAKE_CURRENT_SOURCE_DIR}/${sample}/MainWindow.fleck")
  set_property(DIRECTORY APPEND PROPERTY CMAKE_CONFIGURE_DEPENDS "${layout}")
  file(READ "${layout}" page)
  set(generated_dir "${CMAKE_CURRENT_BINARY_DIR}/generated/${sample}")
  configure_file(page.hpp.in "${generated_dir}/page.hpp" @ONLY)
  add_executable(${sample} ${sample}/main.cpp)
  target_include_directories(${sample} PRIVATE "${generated_dir}")
  target_link_libraries(${sample} PRIVATE Sunfleck::sunfleck)
  target_compile_features(${sample} PRIVATE cxx_std_20)
  if(BUILD_TESTING)
    add_test(NAME ${sample} COMMAND ${sample} --test)
  endif()
endforeach()

install(TARGETS
  counter_c_code counter_c_fleck counter_cpp_code counter_cpp_fleck
  showcase_c_code showcase_c_fleck showcase_cpp_code showcase_cpp_fleck
  mvvm_cpp form_editor desktop_interaction
  RUNTIME DESTINATION native)
