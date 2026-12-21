#pragma once
#include "Private/RenderContext.h"

#include <memory>

namespace cge
{
    class Renderer final
    {
        std::unique_ptr<impl::RenderContext> _context;
        
    public:
        explicit Renderer(SDL_Window* window);
        
        void Render();
    };
}