using UnityEditor;
using UnityEngine;

namespace UFlex.Editor
{
    [InitializeOnLoad]
    internal static class ContentWatcher
    {
        static ContentWatcher() => ObjectChangeEvents.changesPublished += OnChanges;

        private static void OnChanges(ref ObjectChangeEventStream stream)
        {
            for (int i = 0; i < stream.length; i++)
            {
                switch (stream.GetEventType(i))
                {
                    case ObjectChangeKind.ChangeGameObjectStructure:
                        stream.GetChangeGameObjectStructureEvent(i, out ChangeGameObjectStructureEventArgs structure);
#if UNITY_6000_4_OR_NEWER
                        Object changed = EditorUtility.EntityIdToObject(structure.entityId);
#elif UNITY_6000_3_OR_NEWER
                        Object changed = EditorUtility.EntityIdToObject(structure.instanceId);
#else
                        Object changed = EditorUtility.InstanceIDToObject(structure.instanceId);
#endif
                        if (Find(changed) is { } element) element.RefreshContent();
                        break;
                    case ObjectChangeKind.ChangeGameObjectOrComponentProperties:
                        stream.GetChangeGameObjectOrComponentPropertiesEvent(i, out ChangeGameObjectOrComponentPropertiesEventArgs properties);
#if UNITY_6000_4_OR_NEWER
                        Object edited = EditorUtility.EntityIdToObject(properties.entityId);
#elif UNITY_6000_3_OR_NEWER
                        Object edited = EditorUtility.EntityIdToObject(properties.instanceId);
#else
                        Object edited = EditorUtility.InstanceIDToObject(properties.instanceId);
#endif
                        if (edited is not Transform && edited is not FlexElement && Find(edited) is { } owner) owner.MarkContentDirty();
                        break;
                }
            }
        }

        private static FlexElement Find(Object target)
        {
            GameObject owner = target switch
            {
                GameObject gameObject => gameObject,
                Component component when component => component.gameObject,
                _ => null
            };
            return owner && owner.TryGetComponent(out FlexElement element) ? element : null;
        }
    }
}
