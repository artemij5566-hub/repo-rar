using System.Windows;
using System.Windows.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using RepoRar.Models;

namespace RepoRar.ViewModels;

public partial class ProgressViewModel : ObservableObject
{
    private readonly Dispatcher _dispatcher = Application.Current?.Dispatcher ?? Dispatcher.CurrentDispatcher;
    private DateTime _lastUtc = DateTime.UtcNow;
    private long _lastProcessed;

    [ObservableProperty]
    private string title = "Repo rar";

    [ObservableProperty]
    private string statusText = string.Empty;

    [ObservableProperty]
    private double percent;

    [ObservableProperty]
    private string timeRemainingText = "—";

    public void ApplyProgress(ArchiveProgressInfo p)
    {
        void Core()
        {
            Title = p.Phase;
            StatusText = string.IsNullOrEmpty(p.CurrentItem) ? p.Phase : $"{p.Phase}: {p.CurrentItem}";
            if (p.TotalBytes is > 0)
            {
                Percent = Math.Min(100, 100.0 * p.ProcessedBytes / p.TotalBytes.Value);
                UpdateEta(p.ProcessedBytes, p.TotalBytes.Value);
            }
            else
            {
                Percent = 0;
            }
        }

        if (_dispatcher.CheckAccess())
        {
            Core();
        }
        else
        {
            _dispatcher.Invoke(Core);
        }
    }

    private void UpdateEta(long processed, long total)
    {
        var now = DateTime.UtcNow;
        var dt = (now - _lastUtc).TotalSeconds;
        if (dt < 0.4)
        {
            return;
        }

        var rate = (processed - _lastProcessed) / dt;
        _lastUtc = now;
        _lastProcessed = processed;
        if (rate < 1024)
        {
            TimeRemainingText = "Подсчёт…";
            return;
        }

        var remainBytes = Math.Max(0, total - processed);
        var seconds = remainBytes / rate;
        TimeRemainingText = seconds switch
        {
            > 3600 => $"{seconds / 3600:0} ч {seconds % 3600 / 60:0} мин",
            > 60 => $"{seconds / 60:0} мин",
            _ => $"{seconds:0} с",
        };
    }
}
