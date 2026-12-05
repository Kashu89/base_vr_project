using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Manages cricket stumps and bails physics.
/// Keeps stumps upright until struck by a cricket ball, scatters them realistically on impact,
/// notifies CricketGameManager of a wicket, and auto-resets for the next delivery.
/// </summary>
public class StumpsController : MonoBehaviour
{
    [Header("Settings")]
    public bool isBattingEnd = true;
    public float autoResetDelay = 2.5f;

    private struct PiecePose
    {
        public Transform transform;
        public Rigidbody rb;
        public Vector3 localPos;
        public Quaternion localRot;
    }

    private readonly List<PiecePose> _pieces = new List<PiecePose>();
    private bool _broken = false;
    private Coroutine _resetRoutine;

    private void Start()
    {
        InitializePieces();
    }

    public void InitializePieces()
    {
        _pieces.Clear();

        // Remove parent compound collider if individual stump/bail colliders exist
        BoxCollider parentBox = GetComponent<BoxCollider>();
        if (parentBox != null)
        {
            // Keep parentBox as a trigger sensor for reliable high-speed ball detection
            parentBox.isTrigger = true;
        }

        foreach (Transform child in transform)
        {
            Collider col = child.GetComponent<Collider>();
            if (col == null) col = child.gameObject.AddComponent<BoxCollider>();
            col.isTrigger = false;

            Rigidbody rb = child.GetComponent<Rigidbody>();
            if (rb == null) rb = child.gameObject.AddComponent<Rigidbody>();
            rb.mass = child.name.Contains("Bail") ? 0.05f : 0.45f;
            rb.isKinematic = true;
            rb.interpolation = RigidbodyInterpolation.Interpolate;

            _pieces.Add(new PiecePose
            {
                transform = child,
                rb = rb,
                localPos = child.localPosition,
                localRot = child.localRotation
            });
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!isBattingEnd || _broken) return;

        if (other.CompareTag("Ball") || other.GetComponent<BallPhysics>() != null)
        {
            TriggerBowled(other.attachedRigidbody, other.transform.position);
        }
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (!isBattingEnd || _broken) return;

        if (collision.gameObject.CompareTag("Ball") || collision.gameObject.GetComponent<BallPhysics>() != null)
        {
            TriggerBowled(collision.rigidbody, collision.GetContact(0).point);
        }
    }

    private void TriggerBowled(Rigidbody ballRb, Vector3 impactPoint)
    {
        _broken = true;

        Vector3 impactDir = ballRb != null && ballRb.linearVelocity.sqrMagnitude > 0.1f
            ? ballRb.linearVelocity.normalized
            : Vector3.back;

        foreach (var piece in _pieces)
        {
            if (piece.rb == null) continue;
            piece.rb.isKinematic = false;
            Vector3 randomSpread = new Vector3(Random.Range(-1.2f, 1.2f), Random.Range(1.5f, 3.5f), Random.Range(-1.5f, -0.5f));
            piece.rb.AddForce((impactDir * 4.5f) + randomSpread, ForceMode.Impulse);
            piece.rb.AddTorque(Random.insideUnitSphere * 8f, ForceMode.Impulse);
        }

        if (ballRb != null)
        {
            BallOutcomeTracker tracker = ballRb.GetComponent<BallOutcomeTracker>();
            if (tracker != null) tracker.ForceDismissedByStumps();
        }

        if (CricketGameManager.Instance != null)
        {
            CricketGameManager.Instance.RegisterWicket("BOWLED!");
        }

        if (_resetRoutine != null) StopCoroutine(_resetRoutine);
        _resetRoutine = StartCoroutine(AutoResetAfterDelay());
    }

    /// <summary>
    /// Called by WicketKeeperController when the keeper swipes the bails off for a Stumping or Run-Out.
    /// </summary>
    public void BreakBails(string dismissalBanner = "OUT! STUMPED")
    {
        TriggerKeeperDismissal(dismissalBanner);
    }

    public void TriggerKeeperDismissal(string dismissalBanner = "OUT! STUMPED")
    {
        if (!isBattingEnd || _broken) return;
        _broken = true;

        foreach (var piece in _pieces)
        {
            if (piece.rb == null) continue;
            piece.rb.isKinematic = false;
            bool isBail = piece.transform != null && piece.transform.name.Contains("Bail");
            Vector3 swipeDir = new Vector3(Random.Range(-1.4f, 1.4f), isBail ? Random.Range(2.4f, 4.0f) : Random.Range(0.8f, 1.8f), Random.Range(1.2f, 2.8f));
            piece.rb.AddForce(swipeDir * (isBail ? 1.8f : 2.6f), ForceMode.Impulse);
            piece.rb.AddTorque(Random.insideUnitSphere * 10f, ForceMode.Impulse);
        }

        if (CricketGameManager.Instance != null)
        {
            CricketGameManager.Instance.RegisterWicket(dismissalBanner);
        }

        if (_resetRoutine != null) StopCoroutine(_resetRoutine);
        _resetRoutine = StartCoroutine(AutoResetAfterDelay());
    }

    private IEnumerator AutoResetAfterDelay()
    {
        yield return new WaitForSeconds(autoResetDelay);
        ResetStumpsImmediate();
    }

    public void ResetStumpsImmediate()
    {
        if (_resetRoutine != null)
        {
            StopCoroutine(_resetRoutine);
            _resetRoutine = null;
        }

        _broken = false;

        foreach (var piece in _pieces)
        {
            if (piece.rb != null)
            {
                if (!piece.rb.isKinematic)
                {
                    piece.rb.linearVelocity = Vector3.zero;
                    piece.rb.angularVelocity = Vector3.zero;
                }
                piece.rb.isKinematic = true;
            }
            piece.transform.localPosition = piece.localPos;
            piece.transform.localRotation = piece.localRot;
        }
    }
}
