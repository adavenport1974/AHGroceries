namespace AHGroceries.Web.Services;

public sealed class StoreSelectionState
{
    public string? SelectedStoreName { get; private set; }

    public void SelectStore(string storeName)
    {
        if (string.IsNullOrWhiteSpace(storeName))
        {
            return;
        }

        SelectedStoreName = storeName.Trim();
    }
}
