using Microsoft.Maui.Devices.Sensors;
using Microsoft.Maui.Networking;
using Microsoft.Maui.Controls.Maps;
using Microsoft.Maui.Maps;

namespace VehicleTracker;

public partial class MainPage : ContentPage
{
    private bool _isCheckingLocation;
    private Location _lastKnownLocation;

    // Instantiate the Database Service (Make sure DatabaseService.cs exists!)
    private readonly DatabaseService _dbService = new DatabaseService();

    public MainPage()
    {
        InitializeComponent();
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        // Load Vehicle ID from Preferences
        string savedId = Preferences.Get("VehicleID", "#V-8842");
        VehicleIdLabel.Text = $"Vehicle ID: {savedId}";

        CheckConnectivity();
        await StartTrackingAsync();
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        StopTracking();
    }

    // --- NEW: DATABASE & VALIDATION LOGIC ---

    private async void OnSaveTripClicked(object sender, EventArgs e)
    {
        string inputId = TripIdEntry.Text;

        // 1. Validation Rule: Not Empty
        if (string.IsNullOrWhiteSpace(inputId))
        {
            ShowError("Trip ID cannot be empty.");
            return;
        }

        // 2. Validation Rule: Minimum Length
        if (inputId.Length < 3)
        {
            ShowError("Trip ID must be at least 3 characters.");
            return;
        }

        // 3. Validation Rule: Alphanumeric Only
        if (!inputId.All(char.IsLetterOrDigit))
        {
            ShowError("Trip ID must be alphanumeric (letters/numbers only).");
            return;
        }

        // If validation passes:
        ErrorLabel.IsVisible = false;

        // Prepare Data
        string coords = $"{LatLabel.Text}, {LongLabel.Text}";
        string address = AddressLabel.Text;

        try
        {
            // Save to SQLite
            await _dbService.AddTripAsync(inputId, coords, address);

            await DisplayAlert("Success", "Trip saved to local database!", "OK");

            // Reset UI
            TripIdEntry.Text = string.Empty;
        }
        catch (Exception ex)
        {
            await DisplayAlert("Database Error", ex.Message, "OK");
        }
    }

    private void ShowError(string message)
    {
        ErrorLabel.Text = message;
        ErrorLabel.IsVisible = true;
    }

    // --- NAVIGATION & UTILS ---

    private async void OnProfileClicked(object sender, EventArgs e)
    {
        // Navigate to UserPage if it exists
        await Navigation.PushAsync(new UserPage());
    }

    private void OnRefreshClicked(object sender, EventArgs e)
    {
        CheckConnectivity();
        if (_lastKnownLocation != null)
        {
            UpdateMapPosition(_lastKnownLocation);
            _ = GetReadableAddress(_lastKnownLocation);
        }
        else
        {
            StartTrackingAsync();
        }
    }

    // --- TRACKING LOGIC ---

    private async Task StartTrackingAsync()
    {
        try
        {
            if (_isCheckingLocation) return;

            var status = await Permissions.CheckStatusAsync<Permissions.LocationWhenInUse>();
            if (status != PermissionStatus.Granted)
                status = await Permissions.RequestAsync<Permissions.LocationWhenInUse>();

            if (status == PermissionStatus.Granted)
            {
                _isCheckingLocation = true;
                var request = new GeolocationListeningRequest(GeolocationAccuracy.Best, TimeSpan.FromSeconds(3));
                Geolocation.Default.LocationChanged += OnLocationChanged;
                await Geolocation.Default.StartListeningForegroundAsync(request);
            }
        }
        catch (Exception ex) { Console.WriteLine($"Error: {ex.Message}"); }
    }

    private void StopTracking()
    {
        if (_isCheckingLocation)
        {
            Geolocation.Default.StopListeningForeground();
            Geolocation.Default.LocationChanged -= OnLocationChanged;
            _isCheckingLocation = false;
        }
    }

    private void OnLocationChanged(object sender, GeolocationLocationChangedEventArgs e)
    {
        _lastKnownLocation = e.Location;
        MainThread.BeginInvokeOnMainThread(async () =>
        {
            LatLabel.Text = $"{e.Location.Latitude:F5}";
            LongLabel.Text = $"{e.Location.Longitude:F5}";
            UpdateMapPosition(e.Location);
            await GetReadableAddress(e.Location);
        });
    }

    private async Task GetReadableAddress(Location location)
    {
        try
        {
            var placemarks = await Geocoding.Default.GetPlacemarksAsync(location.Latitude, location.Longitude);
            var place = placemarks?.FirstOrDefault();
            if (place != null)
                AddressLabel.Text = $"{place.FeatureName} {place.Thoroughfare}, {place.Locality}";
            else
                AddressLabel.Text = "Unknown Location";
        }
        catch { AddressLabel.Text = "Address Unavailable"; }
    }

    private void UpdateMapPosition(Location location)
    {
        var pos = new Location(location.Latitude, location.Longitude);
        VehicleMap.MoveToRegion(MapSpan.FromCenterAndRadius(pos, Distance.FromKilometers(0.5)));

        if (VehicleMap.Pins.Count > 0) VehicleMap.Pins.Clear();

        VehicleMap.Pins.Add(new Pin
        {
            Label = "Current Location",
            Address = "Active",
            Type = PinType.Place,
            Location = pos
        });
    }

    private void CheckConnectivity()
    {
        var access = Connectivity.Current.NetworkAccess;
        ConnectivityLabel.Text = (access == NetworkAccess.Internet) ? "ONLINE - CONNECTED" : "OFFLINE - NO INTERNET";
        ConnectivityLabel.TextColor = (access == NetworkAccess.Internet) ? Colors.LightGreen : Colors.Red;
    }
}