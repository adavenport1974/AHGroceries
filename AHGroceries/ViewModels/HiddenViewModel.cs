using AHGroceries.Messages;
using AHGroceries.Models;
using AHGroceries.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using Microsoft.Maui.ApplicationModel;

namespace AHGroceries.ViewModels;

public partial class HiddenViewModel : ObservableObject
{
    public IReadOnlyList<UsualItem> HiddenItems => HiddenItemsStore.Items;

    public HiddenViewModel()
    {
        HiddenItemsStore.Items.CollectionChanged += (_, _) =>
            OnPropertyChanged(nameof(HiddenItems));
    }

    [RelayCommand]
    private async Task Unhide(UsualItem item)
    {
        if (item == null) return;

        var removed = false;

        await UiUpdateScheduler.RunAfterRecyclerViewIdleAsync(() =>
        {
            removed = HiddenItemsStore.Items.Remove(item);
        });

        if (!removed) return;

        WeakReferenceMessenger.Default.Send(new UsualItemUnhiddenMessage(item));
    }

    [RelayCommand]
    private async Task UnhideAll()
    {
        var items = HiddenItemsStore.Items.ToList();

        await UiUpdateScheduler.RunAfterRecyclerViewIdleAsync(() =>
        {
            foreach (var item in items)
            {
                HiddenItemsStore.Items.Remove(item);
            }
        });

        foreach (var item in items)
        {
            WeakReferenceMessenger.Default.Send(new UsualItemUnhiddenMessage(item));
        }
    }
}
