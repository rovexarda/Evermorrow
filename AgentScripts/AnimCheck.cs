using System.Linq;
using System.Threading.Tasks;
using UnityEngine;

// Play Mode check: samples decor sprite names twice and reports which ones changed.
public static class AnimCheck
{
    static string[] Sample() =>
        GameObject.Find("Objects").GetComponentsInChildren<SpriteRenderer>().Select(r => r.name + ":" + r.sprite.name).ToArray();

    public static async Task<string> Run()
    {
        if (!Application.isPlaying) return "Not in Play Mode";
        var a = Sample();
        await Task.Delay(400);
        var b = Sample();
        int changed = a.Zip(b, (x, y) => x != y).Count(c => c);
        return $"{changed} of {a.Length} object sprites changed in 0.4 s. Sample: {string.Join(", ", b.Where(s => s.StartsWith("Tree") || s.StartsWith("Sheep")).Take(4))}";
    }
}
