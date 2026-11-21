namespace tp1.Settings;

/// <summary>Section "MongoDb" de appsettings.json.</summary>
public class MongoDbSettings
{
    public string ConnectionString { get; set; } = "mongodb://localhost:27017";
    public string DatabaseName { get; set; } = "CinemaReviews";
    public string ReviewsCollection { get; set; } = "reviews";
}
