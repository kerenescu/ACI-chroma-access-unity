using System;
using System.Collections.Generic;
using UnityEngine;

namespace ChromaAccess.Targets
{
    [AddComponentMenu("ChromaAccess/ChromaAccess Style Controller")]
    [DisallowMultipleComponent]
    public sealed class ChromaStyleController : MonoBehaviour
    {
        private const string ProfileKey = "com.chromaaccess.target.role-profile.v1";

        private readonly Dictionary<ChromaRoleDefinition, List<ChromaAccessTarget>> targets = new();
        private readonly Dictionary<ChromaRoleDefinition, ChromaResolvedStyle> styles = new();
        private ChromaProfileData profile;
        private bool applyPlayerProfile;
        private bool allowSymbols;

        public void SetProfile(ChromaProfileData profile, bool applyPlayerProfile, bool allowSymbols)
        {
            this.profile = profile?.Clone();
            this.applyPlayerProfile = applyPlayerProfile;
            this.allowSymbols = allowSymbols;

            foreach (var (role, instances) in targets)
            {
                var style = Resolve(role);
                if (styles.TryGetValue(role, out var previous) && previous.Equals(style))
                    continue;

                styles[role] = style;
                foreach (var instance in instances)
                    instance.ApplyRoleStyle(style);
            }
        }

        internal void Register(ChromaAccessTarget target)
        {
            var role = target.Role;
            if (!targets.TryGetValue(role, out var instances))
            {
                if (!HasUniqueRoleId(role, target))
                    return;

                instances = new List<ChromaAccessTarget>();
                targets.Add(role, instances);
                styles[role] = Resolve(role);
            }

            instances.Add(target);
            target.ApplyRoleStyle(styles[role]);
        }

        internal void Unregister(ChromaAccessTarget target)
        {
            var role = target.Role;
            if (!role || !targets.TryGetValue(role, out var instances))
                return;

            instances.Remove(target);
            if (instances.Count != 0)
                return;

            targets.Remove(role);
            styles.Remove(role);
        }

        private ChromaResolvedStyle Resolve(ChromaRoleDefinition role) =>
            ChromaStyleResolver.Resolve(role, profile, applyPlayerProfile, allowSymbols);

        private bool HasUniqueRoleId(ChromaRoleDefinition role, ChromaAccessTarget target)
        {
            if (string.IsNullOrWhiteSpace(role.RoleId))
            {
                Debug.LogError($"ChromaAccess role '{role.name}' needs a stable role ID.", target);
                return false;
            }

            foreach (var registered in targets.Keys)
            {
                if (string.Equals(registered.RoleId, role.RoleId, StringComparison.Ordinal))
                {
                    Debug.LogError($"ChromaAccess role ID '{role.RoleId}' is shared by '{registered.name}' and '{role.name}'.", target);
                    return false;
                }
            }

            return true;
        }

        public static ChromaProfileData LoadPlayerProfile()
        {
            string json = PlayerPrefs.GetString(ProfileKey);
            if (!string.IsNullOrEmpty(json))
            {
                try
                {
                    var stored = JsonUtility.FromJson<ChromaProfileData>(json);
                    if (stored != null && stored.schemaVersion == ChromaProfileData.CurrentSchemaVersion)
                        return stored;
                }
                catch (ArgumentException)
                {
                    // Invalid profile data falls back to the role defaults.
                }
            }

            return new ChromaProfileData();
        }

        public static void SavePlayerProfile(ChromaProfileData profile)
        {
            if (profile == null)
                throw new ArgumentNullException(nameof(profile));

            PlayerPrefs.SetString(ProfileKey, JsonUtility.ToJson(profile));
            PlayerPrefs.Save();
        }
    }
}
