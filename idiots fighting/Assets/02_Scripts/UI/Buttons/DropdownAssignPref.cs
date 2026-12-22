using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class DropdownAssignPref : MonoBehaviour
{
    [SerializeField] private TMP_Dropdown Input;
    [SerializeField] private string prefName = "Shaders";

    void Start()
    {
        Input.value = PlayerPrefs.GetInt(prefName);
    }
    
    void Update()
    {
        PlayerPrefs.SetInt(prefName, Input.value);
    }
}
