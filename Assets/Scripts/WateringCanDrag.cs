
using UnityEngine;
using UnityEngine.EventSystems;
using System.Collections;

public class WateringCanDrag : MonoBehaviour
{
    private Camera arCamera;
    private bool isDragging;
    private Plane dragPlane;
    private Vector3 offset;

    [Header("Watering")]
    public Transform wateringTarget;

    private bool hasReachedTarget = false;

    void Start()
    {
        arCamera = Camera.main;
    }

    void Update()
    {
        if (arCamera == null || hasReachedTarget)
            return;

        // Mobile touchscreen input
        if (Input.touchCount > 0)
        {
            Touch touch = Input.GetTouch(0);

            if (touch.phase == TouchPhase.Began)
            {
                if (EventSystem.current != null &&
                    EventSystem.current.IsPointerOverGameObject(touch.fingerId))
                    return;

                StartDrag(touch.position);
            }

            else if (touch.phase == TouchPhase.Moved)
                Drag(touch.position);

            else if (touch.phase == TouchPhase.Ended ||
                     touch.phase == TouchPhase.Canceled)
                isDragging = false;
        }

        // Laptop mouse input
        else
        {
            if (Input.GetMouseButtonDown(0))
            {
                if (EventSystem.current != null &&
                    EventSystem.current.IsPointerOverGameObject())
                    return;

                StartDrag(Input.mousePosition);
            }

            if (Input.GetMouseButton(0))
                Drag(Input.mousePosition);

            if (Input.GetMouseButtonUp(0))
                isDragging = false;
        }
    }

    void StartDrag(Vector2 position)
    {
        Ray ray = arCamera.ScreenPointToRay(position);

        BoxCollider canCollider = GetComponent<BoxCollider>();

        if (canCollider != null &&
            canCollider.Raycast(ray, out RaycastHit hit, 100f))
        {
            dragPlane = new Plane(
                arCamera.transform.forward,
                transform.position
            );

            if (dragPlane.Raycast(ray, out float distance))
            {
                offset = transform.position -
                         ray.GetPoint(distance);

                isDragging = true;
            }
        }
    }

    void Drag(Vector2 position)
    {
        if (!isDragging)
            return;

        Ray ray = arCamera.ScreenPointToRay(position);

        if (dragPlane.Raycast(ray, out float distance))
        {
            transform.position =
                ray.GetPoint(distance) + offset;
        }
    }

    void OnTriggerEnter(Collider other)
    {
        if (hasReachedTarget || !isDragging)
            return;

        if (other.transform == wateringTarget)
        {
            hasReachedTarget = true;
            isDragging = false;

            Animator animator = GetComponent<Animator>();

            if (animator != null)
            {
                animator.enabled = true;
                animator.Play("WateringPour", 0, 0f);
                AudioSource audioSource = GetComponent<AudioSource>();

                if (audioSource != null)
                {
                    audioSource.Play();
                    audioSource.SetScheduledEndTime(AudioSettings.dspTime + 1.5);
                }
            }

            Debug.Log("Watering target reached!");
            StartCoroutine(CompleteWatering());
        }
    }

    IEnumerator CompleteWatering()
    {
        yield return new WaitForSeconds(1.5f);

        PlantPlacement plantPlacement =
            FindFirstObjectByType<PlantPlacement>();

        if (plantPlacement != null)
        {
            plantPlacement.CompleteXanadu();
        }
    }
}