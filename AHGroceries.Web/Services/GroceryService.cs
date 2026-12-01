using AHGroceries.Web.Models;
using System.Net.Http.Json;

namespace AHGroceries.Web.Services;

public sealed class GroceryService(HttpClient httpClient)
{
    public async Task<List<GroceryItem>> GetItemsAsync(
        CancellationToken cancellationToken = default)
    {
        var items = await httpClient.GetFromJsonAsync<List<GroceryItem>>(
            "groceries?select=*&order=sort_order.asc,name.asc",
            cancellationToken);

        return items ?? [];
    }

    public async Task AddItemAsync(
        string name,
        int quantity,
        CancellationToken cancellationToken = default)
    {
        var item = new GroceryItem
        {
            Name = name.Trim(),
            Quantity = Math.Max(1, quantity)
        };

        using var response = await httpClient.PostAsJsonAsync(
            "groceries",
            new[] { item },
            cancellationToken);

        response.EnsureSuccessStatusCode();
    }

    public async Task SetPurchasedAsync(
        string id,
        bool isPurchased,
        CancellationToken cancellationToken = default)
    {
        using var request = new HttpRequestMessage(
            HttpMethod.Patch,
            $"groceries?id=eq.{Uri.EscapeDataString(id)}")
        {
            Content = JsonContent.Create(new
            {
                is_purchased = isPurchased
            })
        };

        using var response = await httpClient.SendAsync(
            request,
            cancellationToken);

        response.EnsureSuccessStatusCode();
    }

    public async Task DeleteItemAsync(
        string id,
        CancellationToken cancellationToken = default)
    {
        using var response = await httpClient.DeleteAsync(
            $"groceries?id=eq.{Uri.EscapeDataString(id)}",
            cancellationToken);

        response.EnsureSuccessStatusCode();
    }

    public async Task SetQuantityAsync(
        string id,
        int quantity,
        CancellationToken cancellationToken = default)
    {
        quantity = Math.Max(1, quantity);

        using var request = new HttpRequestMessage(
            HttpMethod.Patch,
            $"groceries?id=eq.{Uri.EscapeDataString(id)}")
        {
            Content = JsonContent.Create(new
            {
                quantity
            })
        };

        using var response = await httpClient.SendAsync(
            request,
            cancellationToken);

        response.EnsureSuccessStatusCode();
    }

    public async Task SetCategoryAsync(
        string id,
        string category,
        CancellationToken cancellationToken = default)
    {
        var cleanedCategory = string.IsNullOrWhiteSpace(category)
            ? "General"
            : category.Trim();

        using var request = new HttpRequestMessage(
            HttpMethod.Patch,
            $"groceries?id=eq.{Uri.EscapeDataString(id)}")
        {
            Content = JsonContent.Create(new
            {
                category = cleanedCategory
            })
        };

        using var response = await httpClient.SendAsync(
            request,
            cancellationToken);

        response.EnsureSuccessStatusCode();
    }

    public async Task<List<GroceryDepartmentOrder>> GetDepartmentOrderAsync(
        CancellationToken cancellationToken = default)
    {
        var departments =
            await httpClient.GetFromJsonAsync<List<GroceryDepartmentOrder>>(
                "grocery_department_order?select=*&order=sort_order.asc",
                cancellationToken);

        return departments ?? [];
    }

    public async Task SaveDepartmentOrderAsync(
        string category,
        int sortOrder,
        CancellationToken cancellationToken = default)
    {
        var department = new GroceryDepartmentOrder
        {
            Category = category,
            SortOrder = sortOrder
        };

        using var request = new HttpRequestMessage(
            HttpMethod.Post,
            "grocery_department_order")
        {
            Content = JsonContent.Create(new[] { department })
        };

        request.Headers.TryAddWithoutValidation(
            "Prefer",
            "resolution=merge-duplicates,return=minimal");

        using var response = await httpClient.SendAsync(
            request,
            cancellationToken);

        response.EnsureSuccessStatusCode();
    }

    public async Task<List<UsualItem>> GetUsualItemsAsync(
        CancellationToken cancellationToken = default)
    {
        var items = await httpClient.GetFromJsonAsync<List<UsualItem>>(
            "usual_items?select=*&order=category.asc,name.asc",
            cancellationToken);

        return items ?? [];
    }

    public async Task AddUsualItemAsync(
        string name,
        string category,
        CancellationToken cancellationToken = default)
    {
        var item = new
        {
            name = name.Trim(),
            category = string.IsNullOrWhiteSpace(category)
                ? "General"
                : category.Trim()
        };

        using var response = await httpClient.PostAsJsonAsync(
            "usual_items",
            new[] { item },
            cancellationToken);

        response.EnsureSuccessStatusCode();
    }

    public async Task DeleteUsualItemAsync(
        string id,
        CancellationToken cancellationToken = default)
    {
        using var response = await httpClient.DeleteAsync(
            $"usual_items?id=eq.{Uri.EscapeDataString(id)}",
            cancellationToken);

        response.EnsureSuccessStatusCode();
    }

    public async Task AddUsualItemToListAsync(
        UsualItem item,
        CancellationToken cancellationToken = default)
    {
        var groceryItem = new
        {
            name = item.Name.Trim(),
            category = string.IsNullOrWhiteSpace(item.Category)
                ? "General"
                : item.Category.Trim(),
            quantity = 1,
            is_purchased = false,
            added_by = "Me"
        };

        using var response = await httpClient.PostAsJsonAsync(
            "groceries",
            new[] { groceryItem },
            cancellationToken);

        response.EnsureSuccessStatusCode();
    }

    public async Task SetSortOrderAsync(
        string id,
        int sortOrder,
        CancellationToken cancellationToken = default)
    {
        using var request = new HttpRequestMessage(
            HttpMethod.Patch,
            $"groceries?id=eq.{Uri.EscapeDataString(id)}")
        {
            Content = JsonContent.Create(new
            {
                sort_order = sortOrder
            })
        };

        using var response = await httpClient.SendAsync(
            request,
            cancellationToken);

        response.EnsureSuccessStatusCode();
    }

    public async Task ClearGroceryListAsync(
        CancellationToken cancellationToken = default)
    {
        using var response = await httpClient.DeleteAsync(
            "groceries?id=not.is.null",
            cancellationToken);

        response.EnsureSuccessStatusCode();
    }

    public async Task<List<GroceryStoreCategoryOrder>>
        GetStoreCategoryOrderAsync(
            string storeName,
            CancellationToken cancellationToken = default)
    {
        var encodedStoreName =
            Uri.EscapeDataString(storeName);

        var order =
            await httpClient.GetFromJsonAsync<
                List<GroceryStoreCategoryOrder>>(
                    $"grocery_store_category_order" +
                    $"?select=*&store_name=eq.{encodedStoreName}" +
                    "&order=sort_order.asc",
                    cancellationToken);

        return order ?? [];
    }

    public async Task SaveStoreCategoryOrderAsync(
        string storeName,
        string category,
        int sortOrder,
        CancellationToken cancellationToken = default)
    {
        var order = new GroceryStoreCategoryOrder
        {
            StoreName = storeName,
            Category = category,
            SortOrder = sortOrder
        };

        using var request = new HttpRequestMessage(
            HttpMethod.Post,
            "grocery_store_category_order")
        {
            Content = JsonContent.Create(new[] { order })
        };

        request.Headers.TryAddWithoutValidation(
            "Prefer",
            "resolution=merge-duplicates,return=minimal");

        using var response = await httpClient.SendAsync(
            request,
            cancellationToken);

        response.EnsureSuccessStatusCode();
    }

    public async Task<List<string>> GetStoreNamesAsync(
        CancellationToken cancellationToken = default)
    {
        var rows =
            await httpClient.GetFromJsonAsync<
                List<GroceryStoreCategoryOrder>>(
                    "grocery_store_category_order" +
                    "?select=store_name" +
                    "&order=store_name.asc",
                    cancellationToken);

        return rows?
            .Select(row => row.StoreName)
            .Where(name => !string.IsNullOrWhiteSpace(name))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList()
            ?? [];
    }

    public async Task DeleteStoreCategoryOrderAsync(
        string storeName,
        string category,
        CancellationToken cancellationToken = default)
    {
        var encodedStoreName =
            Uri.EscapeDataString(storeName);

        var encodedCategory =
            Uri.EscapeDataString(category);

        using var response = await httpClient.DeleteAsync(
            "grocery_store_category_order" +
            $"?store_name=eq.{encodedStoreName}" +
            $"&category=eq.{encodedCategory}",
            cancellationToken);

        response.EnsureSuccessStatusCode();
    }

    public async Task SetUsualItemCategoryAsync(
        string id,
        string category,
        CancellationToken cancellationToken = default)
    {
        var cleanedCategory = string.IsNullOrWhiteSpace(category)
            ? "General"
            : category.Trim();

        using var request = new HttpRequestMessage(
            HttpMethod.Patch,
            $"usual_items?id=eq.{Uri.EscapeDataString(id)}")
        {
            Content = JsonContent.Create(new
            {
                category = cleanedCategory
            })
        };

        using var response = await httpClient.SendAsync(
            request,
            cancellationToken);

        response.EnsureSuccessStatusCode();
    }
}