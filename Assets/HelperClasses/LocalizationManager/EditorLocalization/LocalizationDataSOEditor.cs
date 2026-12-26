#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Xml;
using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(LanguageDatabase))]
public class LanguageDatabaseSOEditor : Editor
{
    private const string ValueElementName = "value";

    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();

        GUILayout.Space(10);

        LanguageDatabase database = (LanguageDatabase)target;

        if (GUILayout.Button("Export All XML"))
        {
            ExportAll(database);
            Debug.Log("Exported all localization XML files");
        }

        if (GUILayout.Button("Import All XML"))
        {
            ImportAll(database);
            Debug.Log("Imported all localization XML files");
        }

        if (GUILayout.Button("Open Localization Folder"))
            EditorUtility.RevealInFinder(LocalizationPaths.RESOURCES_FULL_PATH);
    }

    private static void ExportAll(LanguageDatabase database)
    {
        if (database == null || database.languages == null)
            return;

        foreach (var language in database.languages)
        {
            if (language == null)
                continue;

            ExportToXML(language);
        }
    }

    private static void ImportAll(LanguageDatabase database)
    {
        if (database == null || database.languages == null)
            return;

        foreach (var language in database.languages)
        {
            if (language == null)
                continue;

            ImportFromXML(language);
        }
    }

    private static void ExportToXML(LocalizationDataSO data)
    {
        if (data == null)
        {
            Debug.LogError("LocalizationDataSO is null!");
            return;
        }

        string folderPath = LocalizationPaths.RESOURCES_FULL_PATH;
        if (!Directory.Exists(folderPath))
            Directory.CreateDirectory(folderPath);

        string path = Path.Combine(folderPath, data.languageName.ToString().ToLowerInvariant() + LocalizationPaths.XML_EXTENSION);

        var settings = new XmlWriterSettings
        {
            Indent = true,
            Encoding = new UTF8Encoding(false),
        };

        HashSet<LocalizationKey> usedKeys = new();

        using (XmlWriter writer = XmlWriter.Create(path, settings))
        {
            writer.WriteStartDocument();
            writer.WriteStartElement("Localization");

            if (data.entries != null)
            {
                foreach (var entry in data.entries)
                {
                    if (entry == null)
                        continue;

                    if (!usedKeys.Add(entry.key))
                    {
                        Debug.LogError($"Duplicate key: {entry.key}");
                        continue;
                    }

                    writer.WriteStartElement("Entry");
                    writer.WriteAttributeString("key", entry.key.ToString());

                    // Values are stored as element text so line breaks and
                    // whitespace are preserved (XML attributes normalize them).
                    writer.WriteElementString(ValueElementName, entry.value ?? string.Empty);
                    writer.WriteEndElement();
                }
            }

            writer.WriteEndElement();
            writer.WriteEndDocument();
        }

        Debug.Log($"Exported XML: {path}");
        AssetDatabase.Refresh();
    }

    private static void ImportFromXML(LocalizationDataSO data)
    {
        if (data == null)
            return;

        string path = LocalizationPaths.GetFullPath(data.languageName.ToString());
        if (!File.Exists(path))
        {
            Debug.LogError($"XML file not found: {path}");
            return;
        }

        var doc = new XmlDocument();
        doc.Load(path);

        XmlNodeList nodes = doc.SelectNodes("//Entry");
        List<LocalizationEntry> importedEntries = new();

        if (nodes != null)
        {
            foreach (XmlNode node in nodes)
            {
                string keyString = node.Attributes?["key"]?.Value;
                if (!System.Enum.TryParse(keyString, out LocalizationKey key))
                {
                    Debug.LogWarning($"Invalid key found in XML: {keyString}");
                    continue;
                }

                // Backwards compatible: legacy files stored the value as an
                // attribute, new files store it as a child element.
                string value = node.SelectSingleNode(ValueElementName)?.InnerText
                               ?? node.Attributes?["value"]?.Value
                               ?? string.Empty;

                importedEntries.Add(new LocalizationEntry
                {
                    key = key,
                    value = value
                });
            }
        }

        data.entries = importedEntries;

        EditorUtility.SetDirty(data);
        AssetDatabase.SaveAssets();

        Debug.Log($"Imported XML into {data.languageName}");
    }
}
#endif
