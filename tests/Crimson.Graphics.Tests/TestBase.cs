using Crimson.Math;
using piko.SDL3;

namespace Crimson.Graphics.Tests;

public abstract class TestBase : IDisposable
{
    private SDL.Window _window;
    
    protected virtual void Init() { }
    protected virtual void Loop(float dt) { }

    public void Run(string name)
    {
        if (!SDL.Init(SDL.InitFlags.Video | SDL.InitFlags.Events))
            throw new Exception($"Failed to initialize SDL: {SDL.GetError()}");

        _window = SDL.CreateWindow(name, 1280, 720, SDL.WindowFlags.Resizable);
        if (_window.IsNull)
            throw new Exception($"Failed to create window: {SDL.GetError()}");
        
        Renderer.Init(_window);

        Init();
        
        bool running = true;
        while (running)
        {
            while (SDL.PollEvent(out SDL.Event sdlEvent))
            {
                switch ((SDL.EventType) sdlEvent.Type)
                {
                    case SDL.EventType.Quit:
                        running = false;
                        break;

                    case SDL.EventType.WindowResized:
                    {
                        SDL.GetWindowSizeInPixels(_window, out int w, out int h);
                        Renderer.Resize(new Size<uint>((uint) w, (uint) h));
                        
                        break;
                    }
                }
            }
            
            Renderer.NewFrame();
            Loop(1.0f / 60.0f);
            Renderer.Render();
        }
    }

    public virtual void Dispose()
    {
        Renderer.Free();
        SDL.DestroyWindow(_window);
        SDL.Quit();
    }
}