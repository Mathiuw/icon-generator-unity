using System;
using System.Collections.Generic;
using System.Drawing.Printing;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

public class IconThumbnailEditor : EditorWindow
{
    [SerializeField]
    private VisualTreeAsset m_VisualTreeAsset = default;

    [MenuItem("Tools/Icon Editor")]
    public static void ShowExample()
    {
        IconThumbnailEditor wnd = GetWindow<IconThumbnailEditor>();
        wnd.titleContent = new GUIContent("IconThumbnailEditor");
    }

    private ListView m_list;
    private List<SOIconTest> m_props;
    private Vector3Field m_cameraPositionField;
    private Vector3Field m_cameraRotationField;
    private Slider m_objectRotation;
    private Button m_saveBtn;

    [SerializeField]    
    private SOIconTest m_selectedAsset;
    [SerializeField]
    private Texture2D m_previewTexture;

    // Preview
    private int m_size = 512;
    private Scene m_previewScene;
    private GameObject m_cameraObject;
    private Camera m_sceneCamera;

    private GameObject m_instance;

    public void CreateGUI()
    {
        // Each editor window contains a root VisualElement object
        VisualElement root = rootVisualElement;

        // Instantiate UXML
        VisualElement labelFromUXML = m_VisualTreeAsset.Instantiate();
        root.Add(labelFromUXML);

        // Create assets list
        m_list = rootVisualElement.Q<ListView>("List");
        m_props = new List<SOIconTest>();

        // Find all SOIconTest in the assets folder
        string[] assetGuids = AssetDatabase.FindAssets("t:SOIconTest");
        foreach (string guid in assetGuids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            SOIconTest asset = AssetDatabase.LoadAssetAtPath<SOIconTest>(path);
            m_props.Add(asset);
        }

        m_list.itemsSource = m_props;
        m_list.selectionChanged += OnSelectItem;

        // Get references
        rootVisualElement.Q<VisualElement>("Content").dataSource = this;
        m_cameraPositionField = rootVisualElement.Q<Vector3Field>("CameraPosition");
        m_cameraRotationField = rootVisualElement.Q<Vector3Field>("CameraRotation");
        m_objectRotation = rootVisualElement.Q<Slider>("ObjectRotation");

        m_saveBtn = rootVisualElement.Q<Button>("SaveBtn");
        m_saveBtn.clicked += Export;

        m_cameraPositionField.RegisterValueChangedCallback(OnCameraPositionChanged);
        m_cameraRotationField.RegisterValueChangedCallback(OnCameraRotationChanged);
        m_objectRotation.RegisterValueChangedCallback(OnObjectRotationChanged);
    }

    private void Export()
    {
        m_sceneCamera.depthTextureMode = DepthTextureMode.Depth;
        // Set background transparent for icon exporting
        m_sceneCamera.backgroundColor = new Color(0, 0, 0, 0);

        UpdateCamera();
        SaveTextureasPNG(m_previewTexture, m_selectedAsset.name);

        // After expoting icon, backgroung go back to black
        m_sceneCamera.backgroundColor = Color.black;
        UpdateCamera();
    }

    private void SaveTextureasPNG(Texture2D texture, string filename)
    {
        if (!texture)
        {
            Debug.LogError("No texture provided to save");
            return;
        }

        string path = EditorUtility.SaveFilePanel("Save Texture as PNG", Application.dataPath, $"{filename}.png", "png");

        if (string.IsNullOrEmpty(path))
        {
            Debug.Log("Save operation canceled");
            return;
        }

        byte[] pngData = texture.EncodeToPNG();

        if (pngData != null)
        {
            File.WriteAllBytes(path, pngData);
            Debug.Log("Texture saved to: " + path);
        }
        else
        {
            Debug.LogError("Failed to encode texture to PNG");
        }
    }

    private void OnCameraPositionChanged(ChangeEvent<Vector3> evt)
    {
        m_cameraObject.transform.position = evt.newValue;
        UpdateCamera();
    }
    private void OnCameraRotationChanged(ChangeEvent<Vector3> evt)
    {
        m_cameraObject.transform.eulerAngles = evt.newValue;
        UpdateCamera();
    }
    private void OnObjectRotationChanged(ChangeEvent<float> evt)
    {
        m_instance.transform.eulerAngles = new Vector3(0, evt.newValue, 0);
        UpdateCamera();
    }

    private void OnSelectItem(IEnumerable<object> enumerable)
    {
        m_selectedAsset = m_props[m_list.selectedIndex];

        if (!m_previewScene.IsValid())
        {
            m_previewScene = EditorSceneManager.NewPreviewScene();
        }
        if (m_cameraObject == null)
        {
            m_cameraObject = new GameObject("Camera");
            m_cameraObject.transform.position = new Vector3(0, 0, -10);
            m_cameraObject.transform.eulerAngles = Vector3.zero;

            m_sceneCamera = m_cameraObject.AddComponent<Camera>();
            m_sceneCamera.aspect = 1f;
            m_sceneCamera.backgroundColor = Color.black;
            m_sceneCamera.clearFlags = CameraClearFlags.SolidColor;
            m_sceneCamera.targetTexture = new RenderTexture(m_size, m_size, 32, RenderTextureFormat.ARGBFloat);

            SceneManager.MoveGameObjectToScene(m_cameraObject, m_previewScene);

            m_sceneCamera.scene = m_previewScene;

            m_cameraPositionField.value = m_cameraObject.transform.position;
            m_cameraRotationField.value = m_cameraObject.transform.eulerAngles;
        }

        if (m_instance != null)
        {
            DestroyImmediate(m_instance);
        }

        m_instance = (GameObject)PrefabUtility.InstantiatePrefab(m_selectedAsset.prefab, m_previewScene);
        m_instance.transform.position = Vector3.zero;
        m_instance.transform.rotation = Quaternion.identity;

        UpdateCamera();
    }

    private void UpdateCamera()
    {
        m_sceneCamera.Render();

        if (m_previewTexture == null)
        {
            m_previewTexture = new Texture2D(m_size, m_size, TextureFormat.RGBAFloat, false);
        }

        RenderTexture.active = m_sceneCamera.targetTexture;

        m_previewTexture.ReadPixels(new Rect(0,0,m_size,m_size),0,0);
        m_previewTexture.Apply();

        RenderTexture.active = null;
    }
}
