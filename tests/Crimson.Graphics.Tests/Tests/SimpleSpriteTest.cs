namespace Crimson.Graphics.Tests.Tests;

public class SimpleSpriteTest : TestBase
{
    private Texture _texture = null!;
    
    protected override void Init()
    {
        _texture = new Texture("Assets/DEBUG.png");
    }

    public override void Dispose()
    {
        _texture.Dispose();
        base.Dispose();
    }
}