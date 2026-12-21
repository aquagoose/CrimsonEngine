#include <Graphics/Renderer.h>

#include "Core/Logger.h"
#include "Graphics/Private/SDLUtils.h"

using namespace cge;

int main(int argc, char* argv[])
{
    if (!SDL_Init(SDL_INIT_VIDEO))
        CGE_FATAL("Failed to initialize SDL: {}", SDL_GetError());
    
    SDL_Window* window = SDL_CreateWindow("Simple Sprite Test", 1280, 720, 0);
    CGE_SDL_CHECK(window, "Create window");
    
    Renderer* renderer = new Renderer(window);
    
    bool running = true;
    while (running)
    {
        SDL_Event event;
        while (SDL_PollEvent(&event))
        {
            switch (event.type)
            {
                case SDL_EVENT_QUIT:
                    running = false;
            }
        }
        
        renderer->Render();
    }
    
    delete renderer;
    SDL_DestroyWindow(window);
    
    return 0;
}