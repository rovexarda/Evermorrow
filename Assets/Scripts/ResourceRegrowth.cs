using System.Collections.Generic;
using UnityEngine;

// After every night a part of the used up trees and gold stones grows back where it stood.
// Trees and gold are counted apart, so both come back.
[RequireComponent(typeof(DayNightCycle))]
public class ResourceRegrowth : MonoBehaviour
{
    [SerializeField, Range(0f, 1f)] private float part = 0.5f;

    void OnEnable() => GetComponent<DayNightCycle>().DayStarted += GrowBack;
    void OnDisable() => GetComponent<DayNightCycle>().DayStarted -= GrowBack;

    void GrowBack()
    {
        GrowBack(Harvestable.Kind.Tree);
        GrowBack(Harvestable.Kind.Gold);
    }

    void GrowBack(Harvestable.Kind kind)
    {
        List<Harvestable> usedUp = Harvestable.UsedUp.FindAll(h => h.Type == kind);
        int count = Mathf.FloorToInt(usedUp.Count * part + Random.value);   // half of 3 is sometimes 1, sometimes 2
        while (count > 0 && usedUp.Count > 0)
        {
            int i = Random.Range(0, usedUp.Count);
            Harvestable resource = usedUp[i];
            usedUp.RemoveAt(i);
            if (!resource.HasRoom()) continue;   // another one takes its turn
            resource.GrowBack();
            count--;
        }
    }
}
