using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;
using UnityEngine.EventSystems;
using System.Collections;

public class PlantPlacement : MonoBehaviour
{
    [Header("Audio")]
    public AudioSource audioSource;
    public AudioClip snipSound;

    [Header("AR Managers")]
    public ARPlaneManager planeManager;
    public ARRaycastManager raycastManager;
    public ImageTracker imageTracker;

    [Header("Plant Prefabs")]
    public GameObject pothosPrefab;
    public GameObject xanaduPrefab;

    [Header("UI Panels")]
    public GameObject scanPanel;
    public GameObject plantLogPanel;
    public GameObject placementPanel;
    public GameObject pothosPanel;
    public GameObject pothosSuccessPanel;
    public GameObject xanaduPanel;
    public GameObject xanaduSuccessPanel;

    private GameObject selectedPrefab;
    private GameObject spawnedPlant;
    private bool isPlacing = false;
    private bool isTrimming = false;
    private bool hasTrimmed = false;

    private List<ARRaycastHit> hits = new List<ARRaycastHit>();

    public void OpenPlantLog()
    {
        imageTracker.StopImageTracking();

        scanPanel.SetActive(false);
        plantLogPanel.SetActive(true);
        ShowPoster(false);
    }

    public void ReturnToScan()
    {
        plantLogPanel.SetActive(false);
        scanPanel.SetActive(true);

        imageTracker.ResumeImageTracking();
        ShowPoster(true);
    }

    public void SelectPothos()
    {
        selectedPrefab = pothosPrefab;
        StartPlacement();
    }

    public void SelectXanadu()
    {
        selectedPrefab = xanaduPrefab;
        StartPlacement();
    }

    void StartPlacement()
    {
        plantLogPanel.SetActive(false);
        placementPanel.SetActive(true);

        planeManager.enabled = true;

        foreach (ARPlane plane in planeManager.trackables)
        {
            plane.gameObject.SetActive(true);
        }

        isPlacing = true;
    }

    void Update()
    {
        if (!isPlacing)
            return;

        if (Input.touchCount > 0)
        {
            Touch touch = Input.GetTouch(0);

            if (touch.phase == TouchPhase.Began)
            {
                if (EventSystem.current != null &&
                    EventSystem.current.IsPointerOverGameObject(touch.fingerId))
                    return;

                PlacePlant(touch.position);
            }
        }
        else if (Input.GetMouseButtonDown(0))
        {
            if (EventSystem.current != null &&
                EventSystem.current.IsPointerOverGameObject())
                return;

            PlacePlant(Input.mousePosition);
        }
    }

    void PlacePlant(Vector2 position)
    {
        if (raycastManager.Raycast(position, hits,
            TrackableType.PlaneWithinPolygon))
        {
            Pose hitPose = hits[0].pose;

            spawnedPlant = Instantiate(
                selectedPrefab,
                hitPose.position,
                selectedPrefab.transform.rotation
            );

            isPlacing = false;

            StopPlaneDetection();

            if (selectedPrefab == pothosPrefab)
            {
                placementPanel.SetActive(false);
                pothosPanel.SetActive(true);
            }

            else if (selectedPrefab == xanaduPrefab)
            {
                placementPanel.SetActive(false);
                xanaduPanel.SetActive(true);
            }

            Debug.Log("Plant successfully placed!");
        }
    }

    void StopPlaneDetection()
    {
        foreach (ARPlane plane in planeManager.trackables)
        {
            plane.gameObject.SetActive(false);
        }

        planeManager.enabled = false;
    }

    public void ReturnToPlantLog()
    {
        StopAllCoroutines();
        isTrimming = false;
        hasTrimmed = false;
        isPlacing = false;

        if (spawnedPlant != null)
        {
            Destroy(spawnedPlant);
            spawnedPlant = null;
        }

        StopPlaneDetection();

        placementPanel.SetActive(false);
        plantLogPanel.SetActive(true);
        pothosPanel.SetActive(false);
        pothosSuccessPanel.SetActive(false);
        xanaduPanel.SetActive(false);
        xanaduSuccessPanel.SetActive(false);
    }

    void ShowPoster(bool show)
    {
    #if UNITY_EDITOR
        GameObject poster = GameObject.Find("Simulated Tracked Image");

        if (poster != null)
        {
            foreach (Renderer renderer in
                poster.GetComponentsInChildren<Renderer>(true))
            {
                renderer.enabled = show;
            }
        }
    #endif
    }

    public void TrimPothos()
    {
        if (spawnedPlant == null || selectedPrefab != pothosPrefab)
            return;

        if (isTrimming || hasTrimmed)
            return;

        StartCoroutine(TrimSequence());
    }

    IEnumerator TrimSequence()
    {
        isTrimming = true;

        Transform shears = spawnedPlant.transform.Find("shears");
        Transform vine1 = spawnedPlant.transform.Find("extraVine01");
        Transform vine2 = spawnedPlant.transform.Find("extraVine02");

        // Show shears and start animation
        shears.gameObject.SetActive(true);

        // First snip
        yield return new WaitForSeconds(0.5f);
        vine1.gameObject.SetActive(false);
        audioSource.PlayOneShot(snipSound);
        vine1.gameObject.SetActive(false);

        // Second snip
        yield return new WaitForSeconds(0.5f);
        vine2.gameObject.SetActive(false);
        audioSource.PlayOneShot(snipSound);
        vine2.gameObject.SetActive(false);

        // Finish animation and hide shears
        yield return new WaitForSeconds(0.5f);
        shears.gameObject.SetActive(false);

        isTrimming = false;
        hasTrimmed = true;

        // Show mission completion popup
        pothosSuccessPanel.SetActive(true);

        Debug.Log("Pothos successfully trimmed!");
    }
}