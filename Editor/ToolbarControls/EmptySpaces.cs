#if UNITY_6000_3_OR_NEWER

using UnityEditor.Toolbars;

namespace Flexy.Core.Editor.ToolbarControls;

public class EmptySpaces
{
	[MainToolbarElement("Flexy/EmptySpaces/01", defaultDockPosition = MainToolbarDockPosition.Left, menuPriority = 500)]
	public static MainToolbarElement CreateToolbarElement_01()
	{
		return UnityEditorTopToolbar.CreateCustomElement(Creator);
	}
		
	[MainToolbarElement("Flexy/EmptySpaces/02", defaultDockPosition = MainToolbarDockPosition.Left, menuPriority = 500)]
	public static MainToolbarElement CreateToolbarElement_02()
	{
		return UnityEditorTopToolbar.CreateCustomElement(Creator);
	}
		
	[MainToolbarElement("Flexy/EmptySpaces/03", defaultDockPosition = MainToolbarDockPosition.Left, menuPriority = 500)]
	public static MainToolbarElement CreateToolbarElement_03()
	{
		return UnityEditorTopToolbar.CreateCustomElement(Creator);
	}
		
	[MainToolbarElement("Flexy/EmptySpaces/04", defaultDockPosition = MainToolbarDockPosition.Left, menuPriority = 500)]
	public static MainToolbarElement CreateToolbarElement_04()
	{
		return UnityEditorTopToolbar.CreateCustomElement(Creator);
	}
		
	private static VisualElement Creator ( ) => new (){style = { width = 120 }};
}
#endif