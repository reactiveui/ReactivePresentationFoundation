# Pinned WPF source evidence

Commit: 4726a1a94599e1c2aa090f5326e2ca930f016c7d. Retrieved with `git show` from /tmp/rpf-arc-foundation23/wpf.

## src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/FrameworkTemplate.cs
Full source SHA-256: 3a8fdb469d861f8a937fa5174b7549c93227059d1c403c1dd0350234860f6a12

```text
177:         /// </summary>
178:         [Ambient]
179:         [DefaultValue(null)]
180:         public TemplateContent Template
181:         {
182:             get
183:             {
184:                 return _templateHolder;
185:             }
186:             set
187:             {
188:                 CheckSealed();
189: 
190:                 if (!_hasXamlNodeContent)
191:                 {
192:                     value.OwnerTemplate = this;
193:                     value.ParseXaml();
194:                     _templateHolder = value;
195:                     _hasXamlNodeContent = true;
196:                 }
197:                 else
198:                 {
199:                     throw new System.Windows.Markup.XamlParseException(SR.TemplateContentSetTwice);
200:                 }
201:             }
202:         }
203: 
204:         /// <summary>
205:         ///     The collection of resources that can be
206:         ///     consumed by the container and its sub-tree.
207:         /// </summary>
208:         [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
209:         [Ambient]
210:         public ResourceDictionary Resources
211:         {
212:             get
213:             {
```

```text
1304:         //
1305:         //  TargetType for ControlTemplate
1306:         //
1307:         internal virtual Type TargetTypeInternal
1308:         {
1309:             get { return null; }
1310:         }
1311: 
1312:         // Subclasses must provide a way for the parser to directly set the
1313:         // target type.
1314:         internal abstract void SetTargetTypeInternal(Type targetType);
1315: 
1316:         //
1317:         //  DataType for DataTemplate
1318:         //
1319:         internal virtual object DataTypeInternal
1320:         {
1321:             get { return null; }
1322:         }
1323: 
1324:         #region ISealable
1325: 
1326:         /// <summary>
1327:         /// Can this template be sealed
1328:         /// </summary>
1329:         bool ISealable.CanSeal
1330:         {
1331:             get { return true; }
1332:         }
1333: 
1334:         /// <summary>
1335:         /// Is this template sealed
1336:         /// </summary>
1337:         bool ISealable.IsSealed
1338:         {
1339:             get { return IsSealed; }
1340:         }
```

```text
567:         // The v3 main parser didn't treat ResourceDictionary as a NameScope, so
568:         // GetXamlType(typeof(ResourceDictionary).IsNameScope returns false. However,
569:         // the v3 template parser did treat RD as a NameScope. So we need to special-case it.
570:         internal static bool IsNameScope(XamlType type)
571:         {
572:             if (typeof(ResourceDictionary).IsAssignableFrom(type.UnderlyingType))
573:             {
574:                 return true;
575:             }
576:             return type.IsNameScope;
577:         }
578: 
579: 
580:         /// <summary>
581:         /// Indicate if this template has optimized content.
582:         /// </summary>
583:         public bool HasContent
584:         {
585:             get
586:             {
587:                 // Verify Context Access
588:                 VerifyAccess();
589: 
590:                 return _hasXamlNodeContent;
591:             }
592:         }
593: 
594: 
595: 
596: 
597:         //  ===========================================================================
598:         //  These methods are invoked when the template has an alternate
599:         //  mechanism of generating a visual tree.
600:         //  ===========================================================================
601: 
602:         #region BuildVisualTree
603: 
```

```text
1059:             }
1060:         }
1061: 
1062:         internal static bool IsNameProperty(XamlMember member, XamlType owner)
1063:         {
1064:             if (member == owner.GetAliasedProperty(XamlLanguage.Name)
1065:                  || XamlLanguage.Name == member)
1066:             {
1067:                 return true;
1068:             }
1069:             return false;
1070:         }
1071: 
1072:         private void HandleAfterBeginInit(object createdObject,
1073:             ref DependencyObject rootObject,
1074:             DependencyObject container,
1075:             FrameworkElement feContainer,
1076:             TemplateNameScope nameScope,
1077:             IEnumerator<String> nameEnumerator)
1078:         {
1079:             // We need to wire names for all FEs and FCEs.  We do this as soon as the object is
1080:             // initalized since it needs to happen before we assign any properties or wire to the parent
1081:             if (!Names.CurrentFrame.InsideNameScope &&
1082:                 (createdObject is FrameworkElement || createdObject is FrameworkContentElement))
1083:             {
1084:                 nameEnumerator.MoveNext();
1085:                 nameScope.RegisterNameInternal(nameEnumerator.Current, createdObject);
1086:             }
1087: 
1088:             Names.CurrentFrame.Instance = createdObject;
1089:         }
1090: 
1091:         private void HandleBeforeProperties(object createdObject,
1092:             ref DependencyObject rootObject,
1093:             DependencyObject container,
1094:             FrameworkElement feContainer,
1095:             INameScope nameScope)
```

## src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/ControlTemplate.cs
Full source SHA-256: cb5196b6bef8bb892cd3e3bbd9d3380a57f72dd0a3704eee6702c23419c915f0

```text
147:         //  TargetType for ControlTemplate. This is override is 
148:         //  so FrameworkTemplate can see this property.
149:         //
150:         internal override Type TargetTypeInternal
151:         {
152:             get 
153:             {  
154:                 if (TargetType != null)
155:                 {
156:                     return TargetType; 
157:                 }
158: 
159:                 return DefaultTargetType;
160:             }
161:         }
162: 
163:         // Subclasses must provide a way for the parser to directly set the
164:         // target type.
165:         internal override void SetTargetTypeInternal(Type targetType)
166:         {
167:             TargetType = targetType;
168:         }
169: 
170:         //
171:         //  Collection of Triggers for a ControlTemplate. This is 
172:         //  override is so FrameworkTemplate can see this property.
173:         //
174:         internal override TriggerCollection TriggersInternal
175:         {
176:             get { return Triggers; }
177:         }
178: 
179:         #endregion NonPublicProperties
180: 
181:         #region Data
182: 
183:         private Type                    _targetType;
```

## src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/DataTemplate.cs
Full source SHA-256: 56c5f07fa24bf093b0b99b52a61898e0bfae6c5ac5161c26da6791ffaef44842

```text
130:         //  TargetType for DataTemplate. This is override is
131:         //  so FrameworkTemplate can see this property.
132:         //
133:         internal override Type TargetTypeInternal
134:         {
135:             get {  return DefaultTargetType; }
136:         }
137: 
138:         // Subclasses must provide a way for the parser to directly set the
139:         // target type.  For DataTemplate, this is not allowed.
140:         internal override void SetTargetTypeInternal(Type targetType)
141:         {
142:             throw new InvalidOperationException(SR.TemplateNotTargetType);
143:         }
144: 
145:         //
146:         //  DataType for DataTemplate. This is override is
147:         //  so FrameworkTemplate can see this property.
148:         //
149:         internal override object DataTypeInternal
150:         {
151:             get {  return DataType; }
152:         }
153: 
154:         //
155:         //  Collection of Triggers for a DataTemplate. This is
156:         //  override is so FrameworkTemplate can see this property.
157:         //
158:         internal override TriggerCollection TriggersInternal
159:         {
160:             get { return Triggers; }
161:         }
162: 
163:         // Target type of DataTrigger is ContentPresenter
164:         internal static Type DefaultTargetType
165:         {
166:             get { return typeof(ContentPresenter); }
```

## src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/TemplateContent.cs
Full source SHA-256: 9185e780a326b8b4d1a966f7c21de5ff6d664f347aa8d3539f5480457b1c1d45

```text
1380: 
1381:         internal XamlType RootType { get; private set; }
1382: 
1383:         internal XamlType GetTypeForName(string name)
1384:         {
1385:             return TemplateLoadData.NamedTypes[name];
1386:         }
1387: 
1388:         internal FrameworkTemplate OwnerTemplate { get; set; }
1389:         internal IXamlObjectWriterFactory ObjectWriterFactory { get; private set; }
1390:         internal XamlObjectWriterSettings ObjectWriterParentSettings { get; private set; }
1391: 
1392:         internal XamlSchemaContext SchemaContext { get; private set; }
1393: 
1394:         //_xamlNodeList is the postProcessed list, not the original template nodes.  TemplateContentConverter
1395:         // and TemplateContent do that processing.
1396:         internal XamlNodeList _xamlNodeList = null;
1397: 
1398:         private static SharedDp _sharedDpInstance = new SharedDp(null, null, null);
1399:         private StackOfFrames Stack
1400:         {
1401:             get
1402:             {
1403:                 return TemplateLoadData.Stack;
1404:             }
1405:             set
1406:             {
1407:                 TemplateLoadData.Stack = value;
1408:             }
1409:         }
1410: 
1411:         //This will be nulled out when the FrameworkTemplate is sealed.
1412:         internal TemplateLoadData TemplateLoadData
1413:         {
1414:             get;
1415:             set;
1416:         }
```

```text
1385:             return TemplateLoadData.NamedTypes[name];
1386:         }
1387: 
1388:         internal FrameworkTemplate OwnerTemplate { get; set; }
1389:         internal IXamlObjectWriterFactory ObjectWriterFactory { get; private set; }
1390:         internal XamlObjectWriterSettings ObjectWriterParentSettings { get; private set; }
1391: 
1392:         internal XamlSchemaContext SchemaContext { get; private set; }
1393: 
1394:         //_xamlNodeList is the postProcessed list, not the original template nodes.  TemplateContentConverter
1395:         // and TemplateContent do that processing.
1396:         internal XamlNodeList _xamlNodeList = null;
1397: 
1398:         private static SharedDp _sharedDpInstance = new SharedDp(null, null, null);
1399:         private StackOfFrames Stack
1400:         {
1401:             get
1402:             {
1403:                 return TemplateLoadData.Stack;
1404:             }
1405:             set
1406:             {
1407:                 TemplateLoadData.Stack = value;
1408:             }
1409:         }
1410: 
1411:         //This will be nulled out when the FrameworkTemplate is sealed.
1412:         internal TemplateLoadData TemplateLoadData
1413:         {
1414:             get;
1415:             set;
1416:         }
1417: 
1418:         internal class ServiceProviderWrapper : ITypeDescriptorContext, IXamlTypeResolver, IXamlNamespaceResolver, IProvideValueTarget
1419:         {
1420:             private IServiceProvider _services;
1421:             internal StackOfFrames Frames { get; set; }
```

```text
660:                                 if (typeof(FrameworkElement).IsAssignableFrom(stack.CurrentFrame.Type.UnderlyingType) ||
661:                                     typeof(FrameworkContentElement).IsAssignableFrom(stack.CurrentFrame.Type.UnderlyingType))
662:                                 {
663:                                     TemplateLoadData.NamedTypes.Add(name, stack.CurrentFrame.Type);
664: 
665:                                     // All FEs and FCEs must have a name.  We assign a default if there was no name provided
666:                                     UpdateSharedPropertyNames(name, sharedProperties, stack.CurrentFrame.Type);
667:                                 }
668:                             }
669:                         }
670: 
671:                         if (typeof(ContentPresenter).IsAssignableFrom(stack.CurrentFrame.Type.UnderlyingType)
672:                             && stack.CurrentFrame.Property.Name == "ContentSource")
673:                         {
674:                             stack.CurrentFrame.ContentSource = xamlReader.Value as String;
675:                         }
676:                     }
677:                     object value = xamlReader.Value;
678:                     StaticResourceExtension staticResource = value as StaticResourceExtension;
679:                     // Process the load-time binding of StaticResources.
680:                     // If this is a simple inline template then the StaticResources will be StaticResourcesExtensions
681:                     // [They also might be node-lists, see LoadTimeBindUnshareableStaticResource()]
682:                     // and we do a full search for the location of the value and hold a deferred reference to it.
683:                     // If the template was in a Resource Dictionary, the RD would have already replaced the
684:                     // StaticResource with a StaticResourceHolder and we need to do a "live stack only" walk
685:                     // to look for RD's that might be closer, for better values.
686:                     if (staticResource != null)
687:                     {
688:                         object obj = null;
689: 
690:                         // Inline Template case:
691:                         if (staticResource.GetType() == typeof(StaticResourceExtension))
692:                         {
693:                             obj = staticResource.TryProvideValueInternal(TemplateLoadData.ServiceProviderWrapper, true/*allowDeferredReference*/, true/*mustReturnDeferredResourceReference*/);
694:                         }
695: 
696:                         // Template in a Resource Dictionary entry case:
```

## src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Markup/DependencyPropertyConverter.cs
Full source SHA-256: 66f17fb24e748c43a12d829e6b082b6fb0067410e33ba652473a01056921a2d7

```text
157:             }
158: 
159:             // We got additional info from either Trigger.SourceName or Setter.TargetName
160:             if (type == null && targetName != null)
161:             {
162:                 IAmbientProvider ambientProvider = serviceProvider.GetService(typeof(IAmbientProvider))
163:                     as System.Xaml.IAmbientProvider;
164:                 XamlSchemaContext schemaContext = (serviceProvider.GetService(typeof(IXamlSchemaContextProvider))
165:                     as IXamlSchemaContextProvider).SchemaContext;
166: 
167:                 type = GetTypeFromName(schemaContext,
168:                     ambientProvider, targetName);
169:             }
170: 
171:             // Still don't have a Type so we need to loop up the chain and grab either Style.TargetType,
172:             // DataTemplate.DataType, or ControlTemplate.TargetType
173:             if (type == null)
174:             {
175:                 IXamlSchemaContextProvider ixscp = (serviceProvider.GetService(typeof(IXamlSchemaContextProvider))
176:                     as IXamlSchemaContextProvider);
177:                 if (ixscp == null)
178:                 {
179:                     throw new NotSupportedException(SR.Format(SR.ParserCannotConvertPropertyValue, "Property", typeof(DependencyProperty).FullName));
180:                 }
181:                 XamlSchemaContext schemaContext = ixscp.SchemaContext;
182: 
183:                 XamlType styleXType = schemaContext.GetXamlType(typeof(Style));
184:                 XamlType frameworkTemplateXType = schemaContext.GetXamlType(typeof(FrameworkTemplate));
185:                 XamlType dataTemplateXType = schemaContext.GetXamlType(typeof(DataTemplate));
186:                 XamlType controlTemplateXType = schemaContext.GetXamlType(typeof(ControlTemplate));
187: 
188:                 List<XamlType> ceilingTypes = new List<XamlType>();
189:                 ceilingTypes.Add(styleXType);
190:                 ceilingTypes.Add(frameworkTemplateXType);
191:                 ceilingTypes.Add(dataTemplateXType);
192:                 ceilingTypes.Add(controlTemplateXType);
193: 
```

```text
180:                 }
181:                 XamlSchemaContext schemaContext = ixscp.SchemaContext;
182: 
183:                 XamlType styleXType = schemaContext.GetXamlType(typeof(Style));
184:                 XamlType frameworkTemplateXType = schemaContext.GetXamlType(typeof(FrameworkTemplate));
185:                 XamlType dataTemplateXType = schemaContext.GetXamlType(typeof(DataTemplate));
186:                 XamlType controlTemplateXType = schemaContext.GetXamlType(typeof(ControlTemplate));
187: 
188:                 List<XamlType> ceilingTypes = new List<XamlType>();
189:                 ceilingTypes.Add(styleXType);
190:                 ceilingTypes.Add(frameworkTemplateXType);
191:                 ceilingTypes.Add(dataTemplateXType);
192:                 ceilingTypes.Add(controlTemplateXType);
193: 
194:                 // We don't look for DataTemplate's DataType since we want to use the TargetTypeInternal instead
195:                 XamlMember styleTargetType = styleXType.GetMember("TargetType");
196:                 XamlMember templateProperty = frameworkTemplateXType.GetMember("Template");
197:                 XamlMember controlTemplateTargetType = controlTemplateXType.GetMember("TargetType");
198: 
199:                 IAmbientProvider ambientProvider = serviceProvider.GetService(typeof(IAmbientProvider))
200:                     as System.Xaml.IAmbientProvider;
201:                 if (ambientProvider == null)
202:                 {
203:                     throw new NotSupportedException(SR.Format(SR.ParserCannotConvertPropertyValue, "Property", typeof(DependencyProperty).FullName));
204:                 }
205:                 AmbientPropertyValue firstAmbientValue = ambientProvider.GetFirstAmbientValue(ceilingTypes, styleTargetType,
206:                     templateProperty, controlTemplateTargetType);
207: 
208:                 if (firstAmbientValue != null)
209:                 {
210:                     if (firstAmbientValue.Value is Type)
211:                     {
212:                         type = (Type)firstAmbientValue.Value;
213:                     }
214:                     else if (firstAmbientValue.Value is TemplateContent)
215:                     {
216:                         TemplateContent tempContent = firstAmbientValue.Value
```

```text
237:         // This only works in templates and it works by looking up the mapping between 
238:         // name and type in the template.  We use ambient lookup to find the Template property
239:         // and then query it for the type.
240:         private static Type GetTypeFromName(XamlSchemaContext schemaContext,
241:             IAmbientProvider ambientProvider,
242:             string target)
243:         {
244:             XamlType frameworkTemplateXType = schemaContext.GetXamlType(typeof(FrameworkTemplate));
245:             XamlMember templateProperty = frameworkTemplateXType.GetMember("Template");
246: 
247:             AmbientPropertyValue ambientValue =
248:                 ambientProvider.GetFirstAmbientValue(new XamlType[] { frameworkTemplateXType }, templateProperty);
249:             TemplateContent templateHolder =
250:                 ambientValue.Value as System.Windows.TemplateContent;
251: 
252:             if (templateHolder != null)
253:             {
254:                 return templateHolder.GetTypeForName(target).UnderlyingType;
255:             }
256:             return null;
257:         }
258:     }
259: }
260: 
```
