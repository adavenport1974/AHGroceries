using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using System.Collections.ObjectModel;
using AHGroceries.Models;
using AHGroceries.Messages;
using AHGroceries.Services;
using Supabase;
using AHGroceries.Collections;

namespace AHGroceries.ViewModels;

public partial class UsualViewModel : ObservableObject
{
    public IReadOnlyList<string> Departments { get; } =
    [
        "Meat and Butcher",
        "Produce / Deli",
        "Bakery",
        "Dairy",
        "Canned goods",
        "Hispanic",
        "Asian",
        "Italian",
        "Snacks",
        "Beverages",
        "Condiments",
        "Health and Beauty",
        "Cleaning",
        "Pet"
    ];

    [ObservableProperty]
    private string _selectedDepartment = "Meat and Butcher";

    private Supabase.Client? _client;
    private readonly SemaphoreSlim _loadLock = new(1, 1);
    private readonly SemaphoreSlim _itemsMutationGate = new(1, 1);
    private string _newFavoriteName = string.Empty;
    private bool _hasLoaded;

    public string NewFavoriteName
    {
        get => _newFavoriteName;
        set => SetProperty(ref _newFavoriteName, value);
    }

    // Keep ONE single collection instance so XAML bindings never break
    public ObservableCollection<UsualItem> UsualItems { get; } = new();

    public ResettableObservableCollection<UsualItemGroup> DepartmentGroups { get; } = new();

    public UsualViewModel()
    {
        WeakReferenceMessenger.Default.Register<GroceryListClearedMessage>(
            this,
            static (recipient, _) =>
            {
                if (recipient is UsualViewModel viewModel)
                {
                    viewModel.ResetOnListStates();
                }
            });

        WeakReferenceMessenger.Default.Register<GroceryItemChangedMessage>(
            this,
            static (recipient, message) =>
            {
                if (recipient is UsualViewModel viewModel)
                {
                    viewModel.UpdateOnListState(message.Value);
                }
            });

        WeakReferenceMessenger.Default.Register<UsualItemUnhiddenMessage>(
            this,
            static (recipient, message) =>
            {
                if (recipient is UsualViewModel viewModel)
                {
                    _ = viewModel.RestoreUnhiddenItemAsync(message.Value);
                }
            });

    }

    public async Task EnsureLoadedAsync()
    {
        if (_hasLoaded) return;

        // Supabase initialization/query code can perform synchronous Android
        // work before its first await. Keep that work off the UI thread so
        // selecting the Shell tab cannot cause an Android ANR.
        await Task.Run(LoadFavoritesAsync);
        _hasLoaded = UsualItems.Count > 0;
    }

    private void ResetOnListStates()
    {
        foreach (var item in UsualItems)
        {
            item.IsOnList = false;
        }

        foreach (var item in HiddenItemsStore.Items)
        {
            item.IsOnList = false;
        }
    }

    private void UpdateOnListState(GroceryItem groceryItem)
    {
        var usualItem = UsualItems.FirstOrDefault(item =>
            string.Equals(item.Name.Trim(), groceryItem.Name.Trim(),
                StringComparison.OrdinalIgnoreCase));

        if (usualItem == null) return;

        usualItem.IsOnList = !groceryItem.IsPurchased;
        // Category changes originate from a Picker callback. Rebuild the
        // bound collection through the same serialized UI path as all other
        // list mutations; changing it directly can race RecyclerView layout.
        _ = UpdateItemsAfterLayoutAsync(ReplaceWithSortedItems);
    }

    private async Task EnsureClientInitializedAsync()
    {
        if (_client != null) return;

        var options = new SupabaseOptions { AutoConnectRealtime = false };
        var client = new Supabase.Client(
            SupabaseConfiguration.Url,
            SupabaseConfiguration.PublishableKey,
            options);
        await client.InitializeAsync();
        _client = client;
    }

    public async Task LoadFavoritesAsync()
    {
        if (!await _loadLock.WaitAsync(0)) return;

        try
        {
            await EnsureClientInitializedAsync().WaitAsync(TimeSpan.FromSeconds(15));
            if (_client == null) return;

            var usualResponse = await _client.From<UsualItem>()
                .Get()
                .WaitAsync(TimeSpan.FromSeconds(15));
            var groceryResponse = await _client.From<GroceryItem>()
                .Get()
                .WaitAsync(TimeSpan.FromSeconds(15));

            var activeGroceryNames = (groceryResponse.Models ?? Enumerable.Empty<GroceryItem>())
                .Where(g => !g.IsPurchased)
                .Select(g => g.Name.Trim())
                .ToHashSet(StringComparer.OrdinalIgnoreCase);

            foreach (var item in usualResponse.Models)
            {
                item.IsOnList = activeGroceryNames.Contains(item.Name.Trim());
                AttachItem(item);
            }

            var sorted = usualResponse.Models
                .Where(item => !HiddenItemsStore.Items.Any(
                    hidden => hidden.Id == item.Id))
                .OrderBy(u => GetDepartmentSortOrder(u.Category))
                .ThenBy(u => u.IsOnList)
                .ThenBy(u => u.Name)
                .ToList();

            await UpdateItemsAfterLayoutAsync(() =>
            {
                UsualItems.Clear();
                foreach (var item in sorted)
                {
                    UsualItems.Add(item);
                }

                RebuildDepartmentGroups();
            });
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error loading favorites: {ex}");
        }
        finally
        {
            _loadLock.Release();
        }
    }

    private async Task SortInPlaceAsync()
    {
        var sorted = UsualItems
            .OrderBy(u => GetDepartmentSortOrder(u.Category))
            .ThenBy(u => u.IsOnList)
            .ThenBy(u => u.Name)
            .ToList();

        await UpdateItemsAfterLayoutAsync(() =>
        {
            UsualItems.Clear();
            foreach (var item in sorted)
            {
                UsualItems.Add(item);
            }

            RebuildDepartmentGroups();
        });
    }

    private async Task UpdateItemsAfterLayoutAsync(Action update)
    {
        await _itemsMutationGate.WaitAsync();
        try
        {
            // Being on the main thread is not enough: CollectionView is backed
            // by RecyclerView, which rejects collection notifications during
            // layout or scrolling.
            await UiUpdateScheduler.RunAfterRecyclerViewIdleAsync(update);
        }
        finally
        {
            _itemsMutationGate.Release();
        }
    }

    [RelayCommand]
    private async Task AddFavorite()
    {
        if (string.IsNullOrWhiteSpace(NewFavoriteName)) return;

        string trimmedName = NewFavoriteName.Trim();

        if (UsualItems.Any(u => string.Equals(u.Name, trimmedName, StringComparison.OrdinalIgnoreCase)))
        {
            MainThread.BeginInvokeOnMainThread(async () =>
            {
                if (Shell.Current != null)
                {
                    await Shell.Current.DisplayAlert("Already Exists", $"'{trimmedName}' is already in your usual items.", "OK");
                }
            });
            return;
        }

        var item = new UsualItem
        {
            Name = trimmedName,
            Category = SelectedDepartment,
            IsOnList = false
        };
        AttachItem(item);
        NewFavoriteName = string.Empty;
        await UpdateItemsAfterLayoutAsync(() =>
        {
            UsualItems.Add(item);
            ReplaceWithSortedItems();
        });

        try
        {
            await EnsureClientInitializedAsync();
            if (_client != null)
                await _client.From<UsualItem>().Insert(item);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error saving favorite: {ex.Message}");
        }
    }

    [RelayCommand]
    private async Task PushToList(UsualItem favorite)
    {
        if (favorite == null) return;

        // Turn card black and slide to bottom smoothly without recreating the list
        favorite.IsOnList = true;
        await SortInPlaceAsync();

        try
        {
            await EnsureClientInitializedAsync();
            if (_client == null) return;

            var response = await _client.From<GroceryItem>()
                                        .Filter("name", Supabase.Postgrest.Constants.Operator.ILike, favorite.Name)
                                        .Get();

            var existing = response?.Models?.FirstOrDefault();

            if (existing != null)
            {
                existing.Quantity += 1;
                existing.IsPurchased = false;
                await _client.From<GroceryItem>().Update(existing);
                WeakReferenceMessenger.Default.Send(
                    new GroceryItemChangedMessage(existing));
            }
            else
            {
                var grocery = new GroceryItem
                {
                    Id = Guid.NewGuid().ToString(),
                    Name = favorite.Name,
                    Category = favorite.Category,
                    Quantity = 1,
                    IsPurchased = false,
                    AddedBy = "Favorites"
                };

                await _client.From<GroceryItem>().Insert(grocery);
                WeakReferenceMessenger.Default.Send(
                    new GroceryItemChangedMessage(grocery));
            }
        }
        catch (Exception ex)
        {
            favorite.IsOnList = false;
            await SortInPlaceAsync();
            System.Diagnostics.Debug.WriteLine($"Error adding to list: {ex}");
        }
    }

    private void ReplaceWithSortedItems()
    {
        var sorted = UsualItems
            .OrderBy(u => GetDepartmentSortOrder(u.Category))
            .ThenBy(u => u.IsOnList)
            .ThenBy(u => u.Name)
            .ToList();

        UsualItems.Clear();
        foreach (var sortedItem in sorted)
        {
            UsualItems.Add(sortedItem);
        }

        RebuildDepartmentGroups();
    }

    private void AttachItem(UsualItem item)
    {
        item.PropertyChanged -= UsualItemPropertyChanged;
        item.PropertyChanged += UsualItemPropertyChanged;
    }

    private async void UsualItemPropertyChanged(
        object? sender,
        System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (sender is not UsualItem item || e.PropertyName != nameof(UsualItem.Category))
        {
            return;
        }

        await UpdateItemsAfterLayoutAsync(ReplaceWithSortedItems);

        try
        {
            await EnsureClientInitializedAsync();
            if (_client != null)
            {
                await _client.From<UsualItem>().Update(item);
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error saving department: {ex}");
        }
    }

    private void RebuildDepartmentGroups()
    {
        var groups = new List<UsualItemGroup>();

        foreach (var department in Departments)
        {
            var items = UsualItems
                .Where(item => string.Equals(item.Category, department, StringComparison.OrdinalIgnoreCase))
                .ToList();

            if (items.Count > 0)
            {
                groups.Add(new UsualItemGroup(department, items));
            }
        }

        var uncategorized = UsualItems
            .Where(item => GetDepartmentSortOrder(item.Category) == Departments.Count)
            .ToList();

        if (uncategorized.Count > 0)
        {
            groups.Add(new UsualItemGroup("Other", uncategorized));
        }

        DepartmentGroups.ReplaceRange(groups);
    }

    private int GetDepartmentSortOrder(string? category)
    {
        var index = Departments.ToList().IndexOf(category ?? string.Empty);
        return index >= 0 ? index : Departments.Count;
    }

    private async Task RestoreUnhiddenItemAsync(UsualItem item)
    {
        if (UsualItems.Any(existing => existing.Id == item.Id)) return;

        item.IsOnList = false;
        await UpdateItemsAfterLayoutAsync(() =>
        {
            UsualItems.Add(item);
            ReplaceWithSortedItems();
        });
    }

    [RelayCommand]
    private async Task SkipFavorite(UsualItem item)
    {
        if (item == null) return;

        await UpdateItemsAfterLayoutAsync(() =>
        {
            int idx = UsualItems.IndexOf(item);
            if (idx >= 0 && idx < UsualItems.Count - 1)
            {
                UsualItems.Move(idx, UsualItems.Count - 1);
                RebuildDepartmentGroups();
            }
        });
    }

    [RelayCommand]
    private async Task HideFavorite(UsualItem item)
    {
        if (item == null) return;

        await UpdateItemsAfterLayoutAsync(() =>
        {
            if (!UsualItems.Remove(item)) return;

            HiddenItemsStore.Items.Add(item);
            RebuildDepartmentGroups();
        });
    }

    [RelayCommand]
    private async Task RefreshFavorites()
    {
        foreach (var item in HiddenItemsStore.Items)
        {
            item.IsOnList = false;
        }

        await UpdateItemsAfterLayoutAsync(() =>
        {
            foreach (var item in UsualItems)
            {
                item.IsOnList = false;
            }

            foreach (var item in HiddenItemsStore.Items)
            {
                UsualItems.Add(item);
            }

            HiddenItemsStore.Items.Clear();
            ReplaceWithSortedItems();
        });
    }

    [RelayCommand]
    private async Task DeleteFavorite(UsualItem item)
    {
        if (item == null) return;

        await UpdateItemsAfterLayoutAsync(() =>
        {
            if (UsualItems.Remove(item))
            {
                RebuildDepartmentGroups();
            }
        });

        await EnsureClientInitializedAsync();
        if (_client != null)
            await _client.From<UsualItem>().Delete(item);
    }
}