
using UnityEngine;
using TMPro;

public class SimpleAnimalInteraction : MonoBehaviour
{
    [Header("Animal Settings")]
    public AudioClip animalSound;
    public string promptMessage = "Press E to hear the animal!";
    public float interactDistance = 4f;

    [Header("References")]
    public Transform player;
    public BoxCollider enclosureCollider;
    public TMP_Text prompt;

    private AudioSource audioSource;
    private bool playerInRange = false;

    void Start()
    {
        audioSource = GetComponent<AudioSource>();

        if (audioSource == null)
        {
            audioSource = gameObject.AddComponent<AudioSource>();
        }

        audioSource.playOnAwake = false;
        audioSource.spatialBlend = 0f;

        if (prompt != null)
        {
            prompt.gameObject.SetActive(false);
        }

        if (player == null)
        {
            GameObject playerObject = GameObject.Find("Player");

            if (playerObject != null)
                player = playerObject.transform;
        }
    }

    void Update()
    {
        if (player == null || enclosureCollider == null)
            return;

        Vector3 closestPoint = enclosureCollider.ClosestPoint(player.position);

        float distance = Vector3.Distance(player.position, closestPoint);

        bool isClose = distance <= interactDistance;

        if (isClose != playerInRange)
        {
            playerInRange = isClose;

            if (prompt != null)
            {
                prompt.text = promptMessage;
                prompt.gameObject.SetActive(playerInRange);
            }
        }

        if (playerInRange && Input.GetKeyDown(KeyCode.E))
        {
            if (animalSound != null)
            {
                audioSource.PlayOneShot(animalSound);
                Debug.Log(gameObject.name + ": Animal sound played!");
            }
        }
    }
}
