file(GLOB_RECURSE CRIMSON_SRC CONFIGURE_DEPENDS *.h *.cpp)

add_library(Crimson STATIC ${CRIMSON_SRC})
target_include_directories(Crimson PUBLIC .)

target_link_libraries(Crimson PUBLIC SDL3::SDL3 stb)