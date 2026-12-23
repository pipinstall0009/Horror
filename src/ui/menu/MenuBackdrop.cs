namespace Horror.UI.Menu;

using Godot;

public partial class MenuBackdrop : ColorRect
{
  public Texture2D? Artwork { get; private set; }
  public ShaderMaterial Post { get; private set; } = null!;

  public override void _Ready()
  {
    MouseFilter = MouseFilterEnum.Ignore;
    Artwork = ResourceLoader.Load<Texture2D>(MenuTheme.ArtworkUid);
    var shader = ResourceLoader.Load<Shader>(MenuTheme.PostShaderUid);
    Post = new ShaderMaterial();
    if (shader is not null)
    {
      Post.Shader = shader;
    }
    Post.SetShaderParameter("art_texture", Artwork);
    Post.SetShaderParameter("cinematic", Artwork is not null);
    Material = Post;
    GetViewport().SizeChanged += Resize;
    Resize();
  }

  private void Resize() => Size = GetViewportRect().Size;

  public override void _ExitTree() => GetViewport().SizeChanged -= Resize;
}
