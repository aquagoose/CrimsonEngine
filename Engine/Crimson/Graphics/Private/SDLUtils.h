#pragma once

#include "Core/Logger.h"

#include <SDL3/SDL.h>

#define CGE_SDL_CHECK(result, operation) if (!result) CGE_FATAL("SDL operation \"" operation "\" failed: {}", SDL_GetError());