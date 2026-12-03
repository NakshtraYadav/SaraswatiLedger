using CommunityToolkit.Mvvm.ComponentModel;

namespace SaraswatiLedger.Desktop.ViewModels;

public abstract partial class PageViewModel(string title, string subtitle) : ObservableObject
{
    public string Title { get; } = title;

    public string Subtitle { get; } = subtitle;
}
