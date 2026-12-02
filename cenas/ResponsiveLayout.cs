using Godot;

[Tool]
public partial class ResponsiveLayout : Control
{
	private Vector2 designSize = new(1152, 720);
	private Control parent;

	[Export]
	public Vector2 DesignSize
	{
		get => designSize;
		set { designSize = value.Max(Vector2.One); Fit(); }
	}

	public override void _EnterTree()
	{
		parent = GetParent<Control>();
		parent.Resized += Fit;
		Fit();
	}

	public override void _ExitTree()
	{
		parent.Resized -= Fit;
		parent = null;
	}

	/// <summary>Centraliza a composição e aplica escala uniforme para preservar as proporções definidas no editor.</summary>
	private void Fit()
	{
		if (parent == null || parent.Size.X <= 0 || parent.Size.Y <= 0) return;
		float factor = Mathf.Min(parent.Size.X / designSize.X, parent.Size.Y / designSize.Y);
		Size = designSize;
		Scale = Vector2.One * factor;
		Position = (parent.Size - designSize * factor) / 2;
	}
}
