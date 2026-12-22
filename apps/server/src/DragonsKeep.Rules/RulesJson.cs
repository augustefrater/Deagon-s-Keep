using System.Text.Json;
using System.Text.Json.Serialization;

namespace DragonsKeep.Rules;

/// <summary>
/// Options JSON du format des règles : les mêmes pour l'importeur, la base (colonnes jsonb) et le moteur,
/// pour qu'une définition soit lue exactement comme elle a été écrite.
/// </summary>
public static class RulesJson
{
    public static JsonSerializerOptions Options { get; } = CreateOptions();

    private static JsonSerializerOptions CreateOptions()
    {
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web)
        {
            // Un champ non nullable absent ou null, ou un champ inconnu (faute de frappe dans un complément
            // écrit à la main), fait échouer la lecture au lieu de passer inaperçu.
            RespectNullableAnnotations = true,
            UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
            // Une clé en double (deux compléments pour le même slug) est une erreur, pas « le dernier gagne ».
            AllowDuplicateProperties = false,
            // PostgreSQL ne conserve pas l'ordre des clés d'un jsonb : relu depuis la base, le discriminant
            // « type » d'un effet n'est plus forcément la première propriété, ce que System.Text.Json
            // exige par défaut.
            AllowOutOfOrderMetadataProperties = true,
        };
        // Enums en texte camelCase, comme dans l'API (« armorClass »), sauf noms explicites (« str »).
        options.Converters.Add(new JsonStringEnumConverter(JsonNamingPolicy.CamelCase));
        // Sans argument, MakeReadOnly refuse des options sans résolveur de types ; true y met le
        // résolveur par réflexion par défaut.
        options.MakeReadOnly(populateMissingResolver: true);
        return options;
    }
}
