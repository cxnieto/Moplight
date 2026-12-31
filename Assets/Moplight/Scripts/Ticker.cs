using System;
using UnityEngine;

/// A frame of its own for what is not an object of the scene.
public class Ticker : MonoBehaviour
{
    public Action tick;
    void Update() => tick?.Invoke();
}
