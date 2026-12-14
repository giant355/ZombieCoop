using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>让模型视觉上跟上真实位置，这样就可以弥补模型animator的root motion产生的偏差</summary>
public class ModelPositionCorrection : MonoBehaviour
{
    // Start is called before the first frame update
    private Vector3 targetPosition;
    private Quaternion targetRotation;
    void Start()
    {
        targetPosition = transform.localPosition;
        targetRotation = transform.localRotation;
    }

    // Update is called once per frame
    private void FixedUpdate()
    {
        Vector3 positionToCorrect = targetPosition - transform.localPosition;
        transform.localPosition += positionToCorrect * 0.01f;

        transform.localRotation = Quaternion.Slerp(transform.localRotation, targetRotation, 0.1f);
    }
}
