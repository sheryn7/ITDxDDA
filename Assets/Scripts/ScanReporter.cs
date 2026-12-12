using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;
using Evergreen.DDA;

public class ScanReporter : MonoBehaviour
{
    private ARTrackedImageManager trackedImageManager;

    private readonly HashSet<string> reported = new HashSet<string>();

    private void Start()
    {
        trackedImageManager = FindFirstObjectByType<ARTrackedImageManager>();

        if (trackedImageManager == null)
        {
            Debug.LogWarning("[DDA] ScanReporter could not find an ARTrackedImageManager.");
            return;
        }

        trackedImageManager.trackablesChanged.AddListener(OnImagesChanged);
    }

    private void OnDestroy()
    {
        if (trackedImageManager != null)
            trackedImageManager.trackablesChanged.RemoveListener(OnImagesChanged);
    }

    private void OnImagesChanged(ARTrackablesChangedEventArgs<ARTrackedImage> args)
    {
        foreach (ARTrackedImage image in args.added)
            Report(image);

        foreach (ARTrackedImage image in args.updated)
            Report(image);
    }

    private void Report(ARTrackedImage image)
    {
        if (image == null) return;
        if (image.trackingState != TrackingState.Tracking) return;

        string targetName = image.referenceImage.name;
        if (string.IsNullOrEmpty(targetName)) return;
        if (reported.Contains(targetName)) return;

        FirebaseDatabaseManager db = FirebaseDatabaseManager.Instance;
        if (db == null || !db.IsBound) return;   // not signed in yet

        reported.Add(targetName);

        Debug.Log("[DDA] Scan reported: " + targetName);
        db.MarkScanned(targetName);
        db.AddScore(GreenhouseContent.Reward);
    }
}