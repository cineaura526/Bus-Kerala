using UnityEngine;

[CreateAssetMenu(menuName = "Kerala Bus/Bus Definition")]
public class BusDefinition : ScriptableObject
{
    public string busId = "KL_Ordinary";
    public GameObject model; // imported FBX containing exterior and interior
    public float mass = 11000f, engineTorque = 700f;
    public Vector3 doorOpenOffset = new Vector3(0f, 0f, -0.9f);
}
