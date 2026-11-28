using UnityEngine;

// Something Stanislav keeps. The inventory shows each one with its lore description --
// the description is where most of the backstory a player can carry around lives.
[CreateAssetMenu(fileName = "NewItem", menuName = "Dear Anna/Item")]
public class ItemData : ScriptableObject
{
    public string id;
    public string displayName;
    [TextArea(3, 10)] public string description;
    public Texture2D icon;

    // Items live in Resources/Story/Items/<id>.asset so any script can resolve an id.
    public static ItemData Load(string id)
    {
        if (string.IsNullOrEmpty(id)) return null;
        return Resources.Load<ItemData>("Story/Items/" + id);
    }
}
