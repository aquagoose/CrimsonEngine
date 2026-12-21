#include "Renderer.h"
#include "Private/RenderContext.h"

namespace cge
{
    Renderer::Renderer(SDL_Window* window)
    {
        _context = std::make_unique<impl::RenderContext>(window);
    }
}
