using System.Text.Json.Serialization;

namespace DragonsKeep.Rules.Definitions;

/// <summary>Les six caractéristiques, abrégées en JSON comme sur une fiche (« str », « dex »…).</summary>
public enum Ability
{
    [JsonStringEnumMemberName("str")] Strength,
    [JsonStringEnumMemberName("dex")] Dexterity,
    [JsonStringEnumMemberName("con")] Constitution,
    [JsonStringEnumMemberName("int")] Intelligence,
    [JsonStringEnumMemberName("wis")] Wisdom,
    [JsonStringEnumMemberName("cha")] Charisma,
}
