// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#nullable disable
using System.Windows.Markup;

namespace System.Xaml;

/// <summary>Supplies ambient values from live and independently saved logical frames.</summary>
public partial class XamlObjectWriter
{
    /// <summary>Searches live and saved logical frames for requested ambient values.</summary>
    private sealed partial class WriterServiceProvider
    {
        /// <summary>The offset from the frame count to the innermost ambient owner.</summary>
        private const int AmbientOwnerOffset = 2;

        /// <inheritdoc/>
        public IEnumerable<AmbientPropertyValue> GetAllAmbientValues(IEnumerable<XamlType> ceilingTypes, bool searchLiveStackOnly, IEnumerable<XamlType> types, params XamlMember[] properties)
        {
            ValidateAmbientProperties(properties);
            return FindAmbientValues(ceilingTypes, searchLiveStackOnly, types, properties, false);
        }

        /// <inheritdoc/>
        public IEnumerable<AmbientPropertyValue> GetAllAmbientValues(IEnumerable<XamlType> ceilingTypes, params XamlMember[] properties) => GetAllAmbientValues(ceilingTypes, false, null, properties);

        /// <inheritdoc/>
        public IEnumerable<object> GetAllAmbientValues(params XamlType[] types)
        {
            ValidateAmbientTypes(types);
            return FindAmbientObjects(types, false);
        }

        /// <inheritdoc/>
        public AmbientPropertyValue GetFirstAmbientValue(IEnumerable<XamlType> ceilingTypes, params XamlMember[] properties)
        {
            ValidateAmbientProperties(properties);
            var values = FindAmbientValues(ceilingTypes, false, null, properties, true);
            return values.Count == 0 ? null : values[0];
        }

        /// <inheritdoc/>
        public object GetFirstAmbientValue(params XamlType[] types)
        {
            ValidateAmbientTypes(types);
            var values = FindAmbientObjects(types, true);
            return values.Count == 0 ? null : values[0];
        }

        /// <summary>Validates the property overload's ambient member arguments.</summary>
        /// <param name="properties">The requested ambient members.</param>
        private static void ValidateAmbientProperties(XamlMember[] properties)
        {
            ArgumentNullException.ThrowIfNull(properties);
            foreach (var property in properties)
            {
                if (property is null)
                {
                    throw new ArgumentException("An ambient property cannot be null.");
                }
            }

            foreach (var property in properties)
            {
                if (!property.IsAmbient)
                {
                    throw new ArgumentException("The requested property is not ambient.", nameof(properties));
                }
            }
        }

        /// <summary>Validates the type overload's ambient type arguments.</summary>
        /// <param name="types">The requested ambient object types.</param>
        private static void ValidateAmbientTypes(XamlType[] types)
        {
            ArgumentNullException.ThrowIfNull(types);
            foreach (var type in types)
            {
                if (type is null)
                {
                    throw new ArgumentException("An ambient type cannot be null.");
                }
            }

            foreach (var type in types)
            {
                if (!type.IsAmbient)
                {
                    throw new ArgumentException("The requested type is not ambient.", nameof(types));
                }
            }
        }

        /// <summary>Appends available ambient properties from a logical owner frame.</summary>
        /// <param name="values">The accumulated search results.</param>
        /// <param name="frame">The logical owner frame.</param>
        /// <param name="lowerFrame">The next inner logical frame.</param>
        /// <param name="properties">The requested ambient members in search order.</param>
        private static void AddAmbientProperties(List<AmbientPropertyValue> values, AmbientFrame frame, AmbientFrame lowerFrame, XamlMember[] properties)
        {
            foreach (var property in properties)
            {
                if (frame.Instance is null || frame.Type?.CanAssignTo(property.DeclaringType) != true)
                {
                    continue;
                }

                AddAmbientProperty(values, frame, lowerFrame, property);
            }
        }

        /// <summary>Appends an in-flight or available stored value for one ambient member.</summary>
        /// <param name="values">The accumulated search results.</param>
        /// <param name="frame">The logical owner frame.</param>
        /// <param name="lowerFrame">The next inner logical frame.</param>
        /// <param name="property">The requested ambient member.</param>
        private static void AddAmbientProperty(List<AmbientPropertyValue> values, AmbientFrame frame, AmbientFrame lowerFrame, XamlMember property)
        {
            if (property == frame.Member && lowerFrame.Instance is not null && lowerFrame.Type?.IsUsableDuringInitialization == false)
            {
                if (lowerFrame.Instance is not MarkupExtension)
                {
                    values.Add(new(property, lowerFrame.Instance));
                }
            }
            else if (frame.Instance is not IQueryAmbient query || query.IsAmbientPropertyAvailable(property.Name))
            {
                values.Add(new(property, property.Invoker.GetValue(frame.Instance)));
            }
        }

        /// <summary>Appends requested ambient objects from a single logical frame.</summary>
        /// <param name="values">The accumulated search results.</param>
        /// <param name="frame">The logical frame to inspect.</param>
        /// <param name="types">The requested ambient object types, or null.</param>
        private static void AddAmbientTypes(List<AmbientPropertyValue> values, AmbientFrame frame, IEnumerable<XamlType> types)
        {
            if (types is null)
            {
                return;
            }

            foreach (var type in types)
            {
                if (frame.Type?.CanAssignTo(type) == true && frame.Instance is not null)
                {
                    values.Add(new(null, frame.Instance));
                }
            }
        }

        /// <summary>Searches logical owners from the inner frame to the requested ceiling.</summary>
        /// <param name="ceilingTypes">The exact types that end the search.</param>
        /// <param name="searchLiveStackOnly">Whether to stop before saved ancestry.</param>
        /// <param name="types">The requested ambient object types, or null.</param>
        /// <param name="properties">The requested ambient members in search order.</param>
        /// <param name="first">Whether to stop at the first matching frame.</param>
        /// <returns>The eagerly collected matching ambient values.</returns>
        private List<AmbientPropertyValue> FindAmbientValues(IEnumerable<XamlType> ceilingTypes, bool searchLiveStackOnly, IEnumerable<XamlType> types, XamlMember[] properties, bool first)
        {
            var ceilings = ceilingTypes is null ? null : new List<XamlType>(ceilingTypes);
            var values = new List<AmbientPropertyValue>();
            var frames = ProjectFrames();
            var savedCount = SavedFrameCount;
            for (var index = frames.Count - AmbientOwnerOffset; index >= 0; index--)
            {
                if (searchLiveStackOnly && index < savedCount)
                {
                    break;
                }

                var frame = frames[index];
                AddAmbientTypes(values, frame, types);
                AddAmbientProperties(values, frame, frames[index + 1], properties);
                if ((first && values.Count != 0) || ceilings?.Contains(frame.Type) == true)
                {
                    break;
                }
            }

            return values;
        }

        /// <summary>Searches logical owners for ambient objects in type request order.</summary>
        /// <param name="types">The validated ambient object types.</param>
        /// <param name="first">Whether to return immediately after the first match.</param>
        /// <returns>The eagerly collected matching ambient objects.</returns>
        private List<object> FindAmbientObjects(XamlType[] types, bool first)
        {
            var values = new List<object>();
            var frames = ProjectFrames();
            for (var index = frames.Count - AmbientOwnerOffset; index >= 0; index--)
            {
                var frame = frames[index];
                foreach (var type in types)
                {
                    if (frame.Type?.CanAssignTo(type) == true && frame.Instance is not null)
                    {
                        values.Add(frame.Instance);
                        if (first)
                        {
                            return values;
                        }
                    }
                }
            }

            return values;
        }
    }
}
