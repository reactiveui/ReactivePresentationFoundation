// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#nullable disable
namespace System.Xaml;

/// <summary>Supplies ambient values from the writer's active object frames.</summary>
public partial class XamlObjectWriter
{
    /// <summary>Searches active frames for the ambient values requested by extensions.</summary>
    private sealed partial class WriterServiceProvider
    {
        /// <inheritdoc/>
        public IEnumerable<AmbientPropertyValue> GetAllAmbientValues(IEnumerable<XamlType> ceilingTypes, bool searchLiveStackOnly, IEnumerable<XamlType> types, params XamlMember[] properties)
        {
            ArgumentNullException.ThrowIfNull(properties);
            XamlType[] ceilings = ceilingTypes is null ? [] : [.. ceilingTypes];
            XamlType[] requested = types is null ? [] : [.. types];
            return [.. FindAmbientValues(ceilings, requested, properties)];
        }

        /// <inheritdoc/>
        public IEnumerable<AmbientPropertyValue> GetAllAmbientValues(IEnumerable<XamlType> ceilingTypes, params XamlMember[] properties) => GetAllAmbientValues(ceilingTypes, false, null, properties);

        /// <inheritdoc/>
        public IEnumerable<object> GetAllAmbientValues(params XamlType[] types)
        {
            ArgumentNullException.ThrowIfNull(types);
            return AmbientObjects(GetAllAmbientValues(null, false, types));
        }

        /// <inheritdoc/>
        public AmbientPropertyValue GetFirstAmbientValue(IEnumerable<XamlType> ceilingTypes, params XamlMember[] properties)
        {
            using var values = GetAllAmbientValues(ceilingTypes, properties).GetEnumerator();
            return values.MoveNext() ? values.Current : null;
        }

        /// <inheritdoc/>
        public object GetFirstAmbientValue(params XamlType[] types)
        {
            using var values = GetAllAmbientValues(types).GetEnumerator();
            return values.MoveNext() ? values.Current : null;
        }

        /// <summary>Projects the captured ambient values when they are enumerated.</summary>
        /// <param name="values">The captured values.</param>
        /// <returns>The ambient objects in search order.</returns>
        private static IEnumerable<object> AmbientObjects(IEnumerable<AmbientPropertyValue> values)
        {
            foreach (var value in values)
            {
                yield return value.Value;
            }
        }

        /// <summary>Enumerates requested object and property values on one frame.</summary>
        /// <param name="frame">The active object to inspect.</param>
        /// <param name="types">The requested ambient object types.</param>
        /// <param name="properties">The requested ambient members.</param>
        /// <returns>The matching values from this frame.</returns>
        private static IEnumerable<AmbientPropertyValue> AmbientValues(ObjectFrame frame, XamlType[] types, XamlMember[] properties)
        {
            foreach (var type in types)
            {
                if (frame.Type.CanAssignTo(type))
                {
                    yield return new AmbientPropertyValue(null, frame.Instance);
                }
            }

            foreach (var property in properties)
            {
                if (property.IsAmbient && frame.Type.CanAssignTo(property.TargetType))
                {
                    yield return new AmbientPropertyValue(property, property.Invoker.GetValue(frame.Instance));
                }
            }
        }

        /// <summary>Enumerates matching values from the inner frame to the search ceiling.</summary>
        /// <param name="ceilings">The object types that end the search.</param>
        /// <param name="types">The requested ambient object types.</param>
        /// <param name="properties">The requested ambient members.</param>
        /// <returns>The matching ambient values in search order.</returns>
        private IEnumerable<AmbientPropertyValue> FindAmbientValues(XamlType[] ceilings, XamlType[] types, XamlMember[] properties)
        {
            var frames = _writer._frames.ToArray();
            for (var index = frames.Length - 1; index >= 0; index--)
            {
                var frame = frames[index];
                if (!frame.Created)
                {
                    continue;
                }

                foreach (var value in AmbientValues(frame, types, properties))
                {
                    yield return value;
                }

                foreach (var ceiling in ceilings)
                {
                    if (frame.Type.CanAssignTo(ceiling))
                    {
                        yield break;
                    }
                }
            }
        }
    }
}
