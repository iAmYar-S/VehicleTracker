using SQLite;

namespace VehicleTracker
{
    public class DatabaseService
    {
        private SQLiteAsyncConnection _database;

        async Task Init()
        {
            if (_database != null)
                return;

            // Define the path to the database file on the device
            var dbPath = Path.Combine(FileSystem.AppDataDirectory, "VehicleTrips.db");

            _database = new SQLiteAsyncConnection(dbPath);

            // Create the table if it doesn't exist
            await _database.CreateTableAsync<TripLog>();
        }

        public async Task AddTripAsync(string tripId, string coords, string address)
        {
            await Init();

            var trip = new TripLog
            {
                TripId = tripId,
                Coordinates = coords,
                Address = address,
                Timestamp = DateTime.Now
            };

            await _database.InsertAsync(trip);
        }

        public async Task<List<TripLog>> GetTripsAsync()
        {
            await Init();
            return await _database.Table<TripLog>().OrderByDescending(t => t.Timestamp).ToListAsync();
        }
    }
}