using System.Collections;
using System.Collections.Generic;
using Unity.VisualScripting;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.InputSystem.LowLevel;

public class CreateDuplicates : MonoBehaviour
{
    [SerializeField] private float dilay = 10f;
    [SerializeField] private float destroyDilay = 10f;

    public Color extrudatColor = Color.gray;
    private bool extrudatColorEnabled = false;

    private List<GameObject> extrudatPrefabs = new List<GameObject>();
    int prefCount = 0;

    private float transitionValue;

    void Start()
    {
        gameObject.GetChildGameObjects(extrudatPrefabs);
        prefCount = extrudatPrefabs.Count;
        foreach (GameObject go in extrudatPrefabs)
        {
            go.SetActive(false);
        }

        StartCoroutine(CreateObjs());
    }

    IEnumerator CreateObjs()
    {
        while (true)
        {
            CreateObj();

            if (Random.Range(0, 2) == 0)
            {
                StartCoroutine(Wait());
                CreateObj();
            }
            yield return new WaitForSeconds(dilay);
        }
    }

    IEnumerator Wait()
    {
        yield return new WaitForSeconds((float)(1.0 / 1e3));
    }

    GameObject CreateObj()
    {
        GameObject newObj = Instantiate(extrudatPrefabs[Random.Range(0, prefCount)], gameObject.transform);
        newObj.GetComponent<Rigidbody>().drag = Random.value;
        newObj.GetComponent<BoxCollider>().material.bounciness = Random.value;
        var testure = newObj.GetComponent<Testure>();
        if (testure != null)
        {
            testure.transitionValue = transitionValue;
            testure.SetExtrudatColor(extrudatColor, extrudatColorEnabled);
        }
        newObj.SetActive(true);

        Destroy(newObj, destroyDilay);

        return newObj;
    }

    public void setTransitionValue(float trValue)
    {
        transitionValue = trValue;
    }

    public void setExtrudatColor(Color color)
    {
        setExtrudatColor(color, true);
    }

    public void setExtrudatColor(Color color, bool enabled)
    {
        extrudatColor = color;
        extrudatColorEnabled = enabled;
    }
}
