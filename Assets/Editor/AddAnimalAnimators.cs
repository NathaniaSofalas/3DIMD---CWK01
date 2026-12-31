using UnityEngine;
using UnityEditor;

public class AddAnimalAnimators
{
    [MenuItem("Zoo/Add Animal Animators To Selected")]
    static void Add()
    {
        int n = 0;
        foreach (GameObject root in Selection.gameObjects)
        {
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
            {
                if (!t.name.StartsWith("A_")) continue;
                if (t.GetComponent<AnimalAnimator>() != null) continue;

                AnimalAnimator a = Undo.AddComponent<AnimalAnimator>(t.gameObject);
                string nm = t.name;

                if (nm.Contains("Penguin")) { a.style = AnimalAnimator.Style.Waddle; a.wanderRadius = 1.5f; a.moveSpeed = 0.5f; }
                else if (nm.Contains("Monkey")) { a.style = AnimalAnimator.Style.Hop; a.wanderRadius = 0.8f; a.moveSpeed = 0.6f; }
                else if (nm.Contains("Hippo") || nm.Contains("Lion")) { a.style = AnimalAnimator.Style.Idle; }
                else { a.style = AnimalAnimator.Style.Wander; a.wanderRadius = 1f; a.moveSpeed = 0.35f; }

                if (nm.Contains("Cub") || nm.Contains("Calf") || nm.Contains("Young"))
                { a.moveSpeed *= 1.5f; a.wanderRadius *= 1.3f; }
                n++;
            }
        }
        Debug.Log("Added " + n + " AnimalAnimator scripts");
    }
}