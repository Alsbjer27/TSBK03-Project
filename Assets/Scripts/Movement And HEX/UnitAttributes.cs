using System;
using UnityEngine;

[CreateAssetMenu(menuName = "Hex/Unit Attributes")]
public class UnitAttributes : ScriptableObject
{
   [Tooltip("Climbing and moving through dense terrain (forest, mountain).")]
   [Range(0f, 1f)] public float agility = 0.5f;

   [Tooltip("Heavy enemy sinks in swamp but grip on ice.")]
   [Range(0f, 1f)] public float weight = 0.5f;

   [Tooltip("Below 0.5 the unit cannot enter lava at all.")]
   [Range(0f, 1f)] public float heatResitance = 0f;

   [Tooltip("Movement points per turn. Grass costs 1, so 1 = one grass hex per turn.")]
   public float moveSpeed = 1f;

   [Tooltip("Below 0.5 the unit can not enter water at all")]
   [Range(0f, 1.0f)] public float swimming = 0f;

   [Tooltip("Cost of grass hex. 1 = normal")]
   public float grassCost = 1f;

   [Tooltip("Gills: loses air on land and must get back to water")]
   public bool needsWater = false;

   [Tooltip("Turns a gills unit can stay on land before it starts taking damage")]
   public int maxAir = 40;

   [Tooltip("HP lost per turn when air is empty")]
   public int suffocationDamage = 1;

   public float MoveCost(TerrainType terrain) => terrain switch {
    TerrainType.Grass => grassCost,
    TerrainType.Forest => Mathf.Lerp(3f, 1.5f, agility),
    TerrainType.Swamp => Mathf.Lerp(1.5f, 4f, weight),
    TerrainType.Ice => Mathf.Lerp(2.8f, 1.2f, weight),
    TerrainType.Mountain => agility < 0.3f ? float.PositiveInfinity : Mathf.Lerp(6f, 1.2f, agility),
    TerrainType.Lava => heatResitance < 0.5f ? float.PositiveInfinity : Mathf.Lerp(6f, 1f, heatResitance),
    TerrainType.Water => swimming < 0.5f ? float.PositiveInfinity : Mathf.Lerp(3f, 1f, swimming),
    TerrainType.Neutral => 1f,
    _=> 1f
   };
}
