using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Animation;

namespace RepoRar.Controls;

public partial class GlitchTagline : UserControl
{
    public static readonly DependencyProperty TaglineTextProperty = DependencyProperty.Register(
        nameof(TaglineText),
        typeof(string),
        typeof(GlitchTagline),
        new PropertyMetadata(string.Empty));

    public static readonly DependencyProperty TaglineForegroundProperty = DependencyProperty.Register(
        nameof(TaglineForeground),
        typeof(System.Windows.Media.Brush),
        typeof(GlitchTagline),
        new PropertyMetadata(System.Windows.Media.Brushes.WhiteSmoke));

    public GlitchTagline()
    {
        InitializeComponent();
        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
    }

    public string TaglineText
    {
        get => (string)GetValue(TaglineTextProperty);
        set => SetValue(TaglineTextProperty, value);
    }

    public System.Windows.Media.Brush TaglineForeground
    {
        get => (System.Windows.Media.Brush)GetValue(TaglineForegroundProperty);
        set => SetValue(TaglineForegroundProperty, value);
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        if (Resources["GlitchLoop"] is Storyboard sb)
        {
            sb.Begin(this, true);
        }
    }

    private void OnUnloaded(object sender, RoutedEventArgs e)
    {
        if (Resources["GlitchLoop"] is Storyboard sb)
        {
            sb.Stop(this);
        }
    }
}
