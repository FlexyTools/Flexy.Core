namespace Flexy.Core.Editor.Binding;

[CustomPropertyDrawer(typeof(Binder.BindSource), true)]
public class BindSourceDrawer : PropertyDrawer
{
	internal const	String	AllowBindToAnyMemberKey		= $"Flexy/Core/Binders/AllowBindToAnyMember";
	internal const	String	AllowBindToNonPublicKey		= $"Flexy/Core/Binders/AllowBindToNonPublicMember";
	
	private			Type?	_bindType 			= null;
		
	public override void	OnGUI				( Rect position, SerializedProperty property, GUIContent label )	
	{
		if (_bindType == null)
		{
			var attr	= fieldInfo.GetCustomAttribute<BindToAttribute>(true);
				
			if (attr != null)
			{
				if( attr.BindToType == typeof(void) )
					attr = property.serializedObject.targetObject.GetType( ).GetCustomAttribute<BindToAttribute>(true);
			
				if (attr != null)
					_bindType		= attr.BindToType;
			}
		}
			
		if (_bindType == null)
		{
			GUI.color = Color.red;
			GUILayout.Label( "Property " + property.displayName + " has no BindToAttribute! Add one to go on." );
			GUI.color = Color.white;
			return;
		}

		DrawProp	( property, _bindType, out _ );
		GUILayout.Space(10);
	}
	public override Single	GetPropertyHeight	( SerializedProperty property, GUIContent label )					
	{
		return 0;
	}
		
	public static	void	UpdateMethods		( SerializedProperty componentProp, Type bindType, out List<Object> properties, out List<String> propertyNames, out String[] propertyNamesNice )					
	{
		if (componentProp.propertyType != SerializedPropertyType.ObjectReference)
		{ 
			Debug.Log		( $"[BindSourcePropertyDrawer] - UpdateMethods: Unsupported Type: {componentProp.propertyType}" );

			properties			= new List<Object>();
			propertyNames		= new List<String>();
			propertyNamesNice	= Array.Empty<String>();

			return;
		}

		if (componentProp.objectReferenceValue == null)
		{
			properties			= new List<Object>();
			propertyNames		= new List<String>();
			propertyNamesNice	= Array.Empty<String>();
		}
		else
		{
			var obj				= ((Component)componentProp.objectReferenceValue).gameObject;
			properties			= new List<Object>( );
			propertyNames		= new List<String>( );
			propertyNamesNice	= Array.Empty<String>();
			var propertyNamesNiceList	= new List<String>();

			var allTargets = obj.GetComponents<Component>().Cast<Object>().Prepend(obj).ToList();

			foreach (var component in allTargets)
			{
				if (!component)
					continue;
					
				var seenTypes = new HashSet<Type>();
				var allowBindToAnyMember = EditorPrefs.GetBool(AllowBindToAnyMemberKey, false);
				var allowBindToNonPublic = EditorPrefs.GetBool(AllowBindToNonPublicKey, false);
				
				GetMethodsFromObj(seenTypes, 1, component, component.GetType(), "", bindType, !allowBindToAnyMember, !allowBindToNonPublic, properties, propertyNames, propertyNamesNiceList);
				propertyNamesNice = propertyNamesNiceList.ToArray();
			}
		}
	}
	public static	void	GetMethodsFromObj	( HashSet<Type> seenTypes, int level, Object component, Type? objType, String propPrefix, Type bindType, Boolean onlyBindable, Boolean onlyPublic, List<Object> properties, List<String> propertyNames, List<String> niceNames )												
	{
		if (level >= 3 || objType == null || objType == typeof(Object) || objType == typeof(Component))
			return;
		
		var groupName	= String.Empty;
		var type		= objType;
		
		do
		{
			if (!seenTypes.Add(type))
				break;

			if (type == typeof(Component))
				break;

			foreach (var propertyInfo in type!.GetProperties( BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic ))
			{
				var typeProviderMemberName = default(String);
				var isObsolete = propertyInfo.IsDefined(typeof(ObsoleteAttribute));
				
				if (isObsolete)
					continue;
				
				var attr = propertyInfo.GetCustomAttribute<BindableAttribute>(true);

				if (attr != null)
					typeProviderMemberName	= attr.TypeProvider;

				else if (onlyBindable)
					continue;

				if (onlyPublic && (!propertyInfo.GetMethod?.IsPublic ?? false) && attr == null)
					continue;

				if (bindType.IsAssignableFrom( propertyInfo.PropertyType ))
				{
					properties.Add		( component );
					propertyNames.Add	( propPrefix + propertyInfo.Name );
					var groupAttr		= propertyInfo.GetCustomAttribute<BindableGroupAttribute>(true);
					
					if (groupAttr != null)
						groupName = groupAttr.GroupName;
						
					var memberName	= propertyInfo.Name.Replace('_', ' ');
					niceNames.Add	( GetNiceMemberName( groupName, component.GetType().Name, propPrefix, memberName ) );
				}
				else if (propertyInfo.PropertyType.IsClass && !propertyInfo.PropertyType.IsByRef && propertyInfo.CanRead && type.IsSubclassOf(typeof(MonoBehaviour)) && type != typeof(Component))
				{
					var memberName	= typeProviderMemberName;
					var propType	= propertyInfo.PropertyType;
						
					if  (memberName != null)
					{
						var fieldInfo = type.GetField(memberName, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
						if (fieldInfo != null)
						{
							var o = fieldInfo.GetValue(component);
							if (o is String typeStr) propType = Type.GetType(typeStr);
							else if (o is Type typeObj) propType = typeObj;
						}
							
						var propInfo = type.GetProperty(memberName, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
						if (propInfo != null)
						{
							var o = propInfo.GetValue(component);
							if (o is String typeStr) propType = Type.GetType(typeStr);
							else if (o is Type typeObj) propType = typeObj;
						}
					}
						
					GetMethodsFromObj(seenTypes, level + 1, component, propType, propPrefix + propertyInfo.Name + ".", bindType, onlyBindable, onlyPublic, properties, propertyNames, niceNames);
				}
			}
			type = type.BaseType;
		}
		while (type != null && type != typeof(Object) && type != typeof(Component));

		var seenMethodTypes = new HashSet<Type>();
		type = objType;
		do
		{
			if (!seenMethodTypes.Add(type))
				break;
		
			foreach (var methodInfo in type.GetMethods( BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic ).Where( methodInfo => bindType.IsAssignableFrom( methodInfo.ReturnType )))
			{
				var isObsolete = methodInfo.IsDefined(typeof(ObsoleteAttribute));
				var hasAttr = methodInfo.GetCustomAttribute<BindableAttribute>(true) != null;
				if (isObsolete || onlyBindable && !hasAttr)
					continue;
			
				if (onlyPublic && !methodInfo.IsPublic && !hasAttr)
					continue;
			
				properties.Add		( component );
				propertyNames.Add	( propPrefix + methodInfo.Name );

				var @params		= methodInfo.GetParameters ();
				var groupAttr	= methodInfo.GetCustomAttribute<BindableGroupAttribute>(true);
				
				if (groupAttr != null)
					groupName = groupAttr.GroupName;
					
				var memberName		= methodInfo.Name.Replace('_', ' ');
				var parameterName	= @params.Length == 0 ? "" : @params[0].Name;
				niceNames.Add		( GetNiceMemberName( groupName, component.GetType().Name, propPrefix, $"{memberName} ({parameterName})" ) );
				
			}
						
			type = type.BaseType;
		}
		while (type != null && type != typeof(Object));
	}
	public static	void	DrawProp			( SerializedProperty property, Type bindType, out Type memberType )	
	{
		var componentProp				= property.FindPropertyRelative( "Component" );
		var memberNameProp				= property.FindPropertyRelative( "MemberName" );
		var paramsProp					= property.FindPropertyRelative( "Params" );
		
		var errorString = String.Empty;
		
		GUILayout.BeginHorizontal();
		{
			memberType = typeof(void);
				
			GUILayout.Label( property.displayName );
			EditorGUILayout.PropertyField	( componentProp, GUIContent.none );

			if (componentProp.objectReferenceValue == null)
			{
				GUI.color						= Color.red;
				EditorGUILayout.LabelField		( "Choose Source First!!!" );
				GUI.color						= Color.white;
					
				GUILayout.EndHorizontal();
				return;
			}

			if (String.IsNullOrWhiteSpace(memberNameProp.stringValue))
			{
				GUI.color = Color.red;
				errorString = $"Property not selected !!!";
			}
			else 
			{
				var testName = memberNameProp.stringValue;
			
				if (testName.Contains("."))
					testName = testName.Split('.')[0];
			
				if (componentProp.objectReferenceValue.GetType().GetMember(testName, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic).Length == 0)
				{
					GUI.color = Color.red;
					errorString = $"Source Has No Property named {memberNameProp.stringValue}";
				}
			}
			
			if (GUILayout.Button("."+memberNameProp.stringValue, new GUIStyle(GUI.skin.button) { alignment = TextAnchor.MiddleLeft }, GUILayout.MinWidth(150)))
			{
				UpdateMethods( property.FindPropertyRelative( "Component" ), bindType, out var properties, out var propertyNames, out var propertyNamesNice );
							
				var menu = new GenericMenu();
				var hasGroups = propertyNamesNice.Any(name => name.Contains('/'));
				Object? previousComponent = null;
				for (var i = 0; i < propertyNamesNice.Length; i++)
				{
					var idx = i;
					if (hasGroups && previousComponent != null && previousComponent != properties[idx])
						menu.AddSeparator("");
					previousComponent = properties[idx];
					menu.AddItem(new GUIContent(propertyNamesNice[i]), /*idx == index*/false, () =>
					{
						Undo.RecordObjects(property.serializedObject.targetObjects, "Target Property Changed");
						memberNameProp.stringValue = propertyNames[idx];
						componentProp.objectReferenceValue = properties[idx];
						paramsProp.stringValue = "";
						property.serializedObject.ApplyModifiedProperties();
					});
				}
				menu.ShowAsContext();
			}
			GUI.color = Color.white;
		}
		GUILayout.EndHorizontal();

		var source		= componentProp.objectReferenceValue;
		var memberName	= memberNameProp.stringValue;

		if (source == null || String.IsNullOrWhiteSpace(memberName))
			return;

		var bindTargetType = source.GetType();
			
		while (bindTargetType != typeof(Object))
		{
			var method = bindTargetType.GetMethods( BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic ).FirstOrDefault( methodInfo => methodInfo.Name == memberName && bindType.IsAssignableFrom( methodInfo.ReturnType ) );
			if (method != null)
			{
				var @params = method.GetParameters();
				if (@params.Length == 1)
				{
					var attr = method.GetCustomAttribute<BindableAttribute>( true );
					if (!String.IsNullOrWhiteSpace(attr.Description))
						EditorGUILayout.HelpBox( attr.Description, attr.IsWarning ? MessageType.Warning : MessageType.Info );

					var paramType = @params[0].ParameterType;
						
					try
					{
						
						if (paramType == typeof(String))
						{
							EditorGUI.BeginChangeCheck();
							var val  	= EditorGUILayout.TextField ( ObjectNames.NicifyVariableName( @params[0].Name ), paramsProp.stringValue );
								
							if (EditorGUI.EndChangeCheck())
								paramsProp.stringValue = val;
						}
							
						else if (paramType == typeof(Single))
						{
							EditorGUI.BeginChangeCheck();
							var val  	= EditorGUILayout.FloatField( ObjectNames.NicifyVariableName( @params[0].Name ), paramsProp.stringValue == "" ? 0.0f : Single.Parse( paramsProp.stringValue ) ).ToString(CultureInfo.InvariantCulture );
								
							if (EditorGUI.EndChangeCheck())
								paramsProp.stringValue = val;
						}
					
						else if (paramType == typeof(Boolean))
						{
							EditorGUI.BeginChangeCheck();
							var val  	= EditorGUILayout.Toggle( ObjectNames.NicifyVariableName( @params[0].Name ), paramsProp.stringValue != "" && Boolean.Parse( paramsProp.stringValue ) ).ToString( );
								
							if (EditorGUI.EndChangeCheck())
								paramsProp.stringValue = val;
						}

						else if (paramType.IsEnum)
						{
							EditorGUI.BeginChangeCheck();
							var type	= paramType;
							var val  	= Convert.ToInt32( EditorGUILayout.EnumPopup( ObjectNames.NicifyVariableName( type.Name ), (Enum)Enum.Parse( type, String.IsNullOrEmpty( paramsProp.stringValue ) ? Enum.GetNames(type)[0] : paramsProp.stringValue ) ) ).ToString( );
								
							if (EditorGUI.EndChangeCheck())
								paramsProp.stringValue = val;
						}

						else if (paramType == typeof(Int32))
						{
							EditorGUI.BeginChangeCheck();
							var val  	= EditorGUILayout.IntField  ( ObjectNames.NicifyVariableName( @params[0].Name ), paramsProp.stringValue == "" ? 0 : Int32.Parse( paramsProp.stringValue ) ).ToString( );
								
							if (EditorGUI.EndChangeCheck())
								paramsProp.stringValue = val;
						}
							
						else if (paramType == typeof(GameObject))
						{
							EditorGUILayout.HelpBox( $"Method arameter '{@params[0].ParameterType.Name} {@params[0].Name}' is automatically provided from this GO", MessageType.Info );
							paramsProp.stringValue = "";
						}

						else
						{
							EditorGUILayout.HelpBox( "Method arameter type '"+ @params[0].ParameterType +"' is unsupported", MessageType.Error );
							paramsProp.stringValue = "";
						}
					}
					catch (FormatException)
					{
						paramsProp.stringValue = "";
					}
				}
				else
				{
					EditorGUILayout.HelpBox( "Methods with more than 'ONE' parameter is unsupported", MessageType.Error );
					paramsProp.stringValue = "";
				}

				memberType = method.ReturnType;
					
				break;
			}
			
			var propertyInfo = bindTargetType.GetProperty ( memberName, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic );
			if (propertyInfo != null)
			{
				paramsProp.stringValue = "";
				memberType = propertyInfo.PropertyType;
				break;
			}

			bindTargetType = bindTargetType.BaseType;
		}
		
		if (!String.IsNullOrWhiteSpace(errorString))
		{
			EditorGUILayout.HelpBox(errorString, MessageType.Error);
		}
	}
	
	private static	String	GetNiceMemberName	( String groupName, String componentName, String propPrefix, String memberName )	
	{
		var componentPrefix = componentName.Replace("_", "  ") + ":  " + propPrefix.Replace(".", " . ").Replace("  .  ", " . ");
		var path = String.IsNullOrWhiteSpace(groupName) ? componentPrefix + memberName : componentPrefix + groupName + "/" + memberName;
		return ObjectNames.NicifyVariableName(path);
	}
}
