cmake_minimum_required(VERSION 3.20)
project(stb LANGUAGES C)

set(CMAKE_C_STANDARD 99)

add_library(stb STATIC stb_image.h)
target_include_directories(stb PUBLIC .)

set_target_properties(stb PROPERTIES LINKER_LANGUAGE C)