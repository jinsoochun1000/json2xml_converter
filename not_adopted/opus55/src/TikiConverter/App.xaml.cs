namespace TikiConverter;

public partial class App : Application
{
	public App()
	{
		InitializeComponent();
	}

	protected override Window CreateWindow(IActivationState? activationState)
	{
		return new Window(new MainPage())
		{
			Title = "tiki converter - JSON2XML & XML2JSON Converter",
			Width = 1440,
			Height = 940,
			MinimumWidth = 420,
			MinimumHeight = 600,
		};
	}
}
