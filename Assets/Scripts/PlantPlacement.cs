using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;
using UnityEngine.EventSystems;
using System.Collections;
using UnityEngine.UI;
using TMPro;
using Evergreen.DDA;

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

    [Header("Progress UI")]
    public Image plantLogProgressFill;
    public Image pothosProgressFill;
    public Image xanaduProgressFill;

    public TMP_Text plantLogProgressText;
    public TMP_Text pothosProgressText;
    public TMP_Text xanaduProgressText;

    public GameObject finalSuccessPanel;

    private bool pothosCompleted = false;
    private bool xanaduCompleted = false;

    private List<ARRaycastHit> hits = new List<ARRaycastHit>();

    private void Start()
    {
        StartCoroutine(RestoreCollected());
    }

    private IEnumerator RestoreCollected()
    {
        // Firebase binds after sign-in, which can be a moment after this scene
        // loads; wait for it briefly before asking which plants are collected.
        float remaining = 10f;
        while (remaining > 0f &&
               (FirebaseDatabaseManager.Instance == null || !FirebaseDatabaseManager.Instance.IsBound))
        {
            remaining -= Time.deltaTime;
            yield return null;
        }

        FirebaseDatabaseManager db = FirebaseDatabaseManager.Instance;
        if (db == null || !db.IsBound) yield break;

        db.ReadCollected(collected =>
        {
            pothosCompleted = collected.Contains("pothos");
            xanaduCompleted = collected.Contains("xanadu");
            UpdateProgressUI();
        });
    }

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

        if (pothosCompleted && xanaduCompleted)
        {
            plantLogPanel.SetActive(false);
            finalSuccessPanel.SetActive(true);
        }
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

        pothosCompleted = true;
        UpdateProgressUI();
        MarkCollected("pothos");

        // Show mission completion popup
        pothosSuccessPanel.SetActive(true);

        Debug.Log("Pothos successfully trimmed!");
    }

    public void CompleteXanadu()
    {
        xanaduCompleted = true;
        UpdateProgressUI();
        MarkCollected("xanadu");

        xanaduSuccessPanel.SetActive(true);

        Debug.Log("Xanadu successfully watered!");
    }

    private static void MarkCollected(string plantId)
    {
        FirebaseDatabaseManager db = FirebaseDatabaseManager.Instance;
        if (db != null) db.MarkPlantCollected(plantId);
    }

    public void UpdateProgressUI()
    {
        int completed = 0;

        if (pothosCompleted)
            completed++;

        if (xanaduCompleted)
            completed++;

        float progress = completed / (float)GardenGoal.TotalPlants;

        plantLogProgressFill.fillAmount = progress;
        pothosProgressFill.fillAmount = progress;
        xanaduProgressFill.fillAmount = progress;

        string progressMessage =
            completed + "/" + GardenGoal.TotalPlants;

        plantLogProgressText.text = progressMessage;
        pothosProgressText.text = progressMessage;
        xanaduProgressText.text = progressMessage;
    }

    public void ReturnToHome()
    {
        finalSuccessPanel.SetActive(false);
        plantLogPanel.SetActive(false);

        scanPanel.SetActive(true);

        imageTracker.ResumeImageTracking();
        ShowPoster(true);
    }
}