using UnityEditor;
using UnityEngine;

[CreateAssetMenu(fileName = "Icon_Test", menuName = "Scriptable Objects/Icon Test")]
public class SOIconTest : ScriptableObject
{
    public string label = "Name";
    public Sprite icon;
    public GameObject prefab;
}
