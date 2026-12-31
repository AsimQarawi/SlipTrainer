using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace SlipTrainer
{
    /// <summary>The window behind Slip Trainer > Add a Boxer.</summary>
    class AddBoxerWindow : EditorWindow
    {
        string file = "", boxer = "";
        Vector2 scroll;

        [MenuItem("Slip Trainer/Add a Boxer...", priority = -10)]
        static void Open() => GetWindow<AddBoxerWindow>(true, "Add a Boxer").minSize = new Vector2(430f, 330f);

        void OnGUI()
        {
            scroll = EditorGUILayout.BeginScrollView(scroll);
            EditorGUILayout.HelpBox("1. Choose the GLB file of a person with a skeleton (rigging) and textures.\n2. Give the boxer a file name, or pick one below to change their body.\n3. Press the button. The scene is built again with the boxer in it.", MessageType.Info);

            EditorGUILayout.BeginHorizontal();
            file = EditorGUILayout.TextField("GLB file", file);
            if (GUILayout.Button("Choose...", GUILayout.Width(80f)))
            {
                string chosen = EditorUtility.OpenFilePanel("Choose the 3D body", "", "glb");
                if (chosen.Length > 0) file = chosen;
                GUI.FocusControl(null);
            }
            EditorGUILayout.EndHorizontal();
            boxer = EditorGUILayout.TextField("File name", boxer).Trim();

            GUI.enabled = File.Exists(file) && boxer.Length > 0;
            bool exists = BoxerBuilder.AllBoxers().Any(b => b.name.Equals(boxer, StringComparison.OrdinalIgnoreCase));
            if (GUILayout.Button(exists ? "Give " + boxer + " this body" : "Add this boxer", GUILayout.Height(32f))) Add();
            GUI.enabled = true;

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Your boxers", EditorStyles.boldLabel);
            foreach (BoxerCard card in BoxerBuilder.AllBoxers())
            {
                EditorGUILayout.BeginHorizontal();
                EditorGUILayout.LabelField(card.title, card.label);
                if (GUILayout.Button("Change style", GUILayout.Width(100f))) Select(card);
                if (GUILayout.Button("New body", GUILayout.Width(80f))) boxer = card.name;
                EditorGUILayout.EndHorizontal();
            }
            EditorGUILayout.EndScrollView();
        }

        void Add()
        {
            try
            {
                BoxerCard card = BoxerImporter.Import(file, boxer);
                ProjectBuilder.SetUp();
                Select(card);
                EditorUtility.DisplayDialog("Boxer added", card.title + " is in the game. Set their speed, power, combos and counters in the Inspector, then press Play.", "OK");
            }
            catch (Exception problem)
            {
                Debug.LogException(problem);
                EditorUtility.DisplayDialog("This boxer could not be added", problem.Message, "OK");
            }
        }

        static void Select(BoxerCard card)
        {
            Selection.activeObject = card;
            EditorGUIUtility.PingObject(card);
        }
    }
}
