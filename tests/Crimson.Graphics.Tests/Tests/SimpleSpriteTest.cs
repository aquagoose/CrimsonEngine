using System.Numerics;

namespace Crimson.Graphics.Tests.Tests;

public class SimpleSpriteTest : TestBase
{
    private Texture _texture1 = null!;
    private Texture _texture2 = null!;

    private float _value;
    
    protected override void Init()
    {
        _texture1 = new Texture("Assets/DEBUG.png");
        _texture2 = new Texture("Assets/Bagel.png");
    }

    protected override void Loop(float dt)
    {
        _value += dt;
        if (_value >= float.Pi * 2)
            _value -= float.Pi * 2;
        
        for (int i = 0; i < 10; i++)
            Renderer.DrawImage(_texture1, new Vector2(80 * float.Sin(_value + i) + i * 20, i * 50));
        
        for (int i = 0; i < 10; i++)
            Renderer.DrawImage(_texture2, new Vector2((int)700 + 80 * float.Cos(_value + i) - i * 20, i * 50), new Color(Color.Orange, 0.5f));
    }

    public override void Dispose()
    {
        _texture2.Dispose();
        _texture1.Dispose();
        base.Dispose();
    }
}