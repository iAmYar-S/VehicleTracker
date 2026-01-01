namespace VehicleTracker;

public partial class UserPage : ContentPage
{
    // Initialize the database service
    private readonly DatabaseService _dbService = new DatabaseService();

    public UserPage()
    {
        InitializeComponent();
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        // 1. Load User Preferences (Profile Settings)
        NameEntry.Text = Preferences.Get("DriverName", "John Doe");
        VehicleEntry.Text = Preferences.Get("VehicleID", "#V-8842");

        // 2. Load Real History from SQLite Database
        await LoadHistory();
    }

    private async void OnSaveClicked(object sender, EventArgs e)
    {
        // Save user inputs to local Preferences storage
        Preferences.Set("DriverName", NameEntry.Text);
        Preferences.Set("VehicleID", VehicleEntry.Text);

        await DisplayAlert("Success", "Profile Updated Successfully", "OK");
    }

    private async Task LoadHistory()
    {
        // Fetch the list of saved trips from the database
        // This calls the method we defined in DatabaseService.cs
        var trips = await _dbService.GetTripsAsync();

        // Bind the data to the CollectionView in the UI
        HistoryList.ItemsSource = trips;
    }
}
// DO NOT ADD ANY "public class TripLog" HERE. 
// It is already defined in TripLog.cs. Adding it again causes the CS0101 error.