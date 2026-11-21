using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace tp1.Models;

/// <summary>
/// Avis client stocké dans MongoDB (document). La structure est variable :
/// tags, spoiler et language sont optionnels et n'apparaissent dans le document que s'ils sont renseignés.
/// MovieId est une référence LOGIQUE vers le catalogue SQL Server (aucune clé étrangère possible).
/// </summary>
[BsonIgnoreExtraElements] // tolère les champs ajoutés plus tard par d'autres versions de l'appli
public class Review
{
    [BsonId]
    [BsonRepresentation(BsonType.ObjectId)]
    public string? Id { get; set; }

    [BsonElement("movieId")]
    public int MovieId { get; set; }

    [BsonElement("author")]
    public string Author { get; set; } = string.Empty;

    [BsonElement("rating")]
    public int Rating { get; set; }

    [BsonElement("comment")]
    [BsonIgnoreIfNull]
    public string? Comment { get; set; }

    [BsonElement("tags")]
    [BsonIgnoreIfNull]
    public List<string>? Tags { get; set; }

    [BsonElement("spoiler")]
    [BsonIgnoreIfDefault]
    public bool Spoiler { get; set; }

    [BsonElement("language")]
    [BsonIgnoreIfNull]
    public string? Language { get; set; }

    [BsonElement("createdAt")]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
