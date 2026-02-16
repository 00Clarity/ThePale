using UnityEngine;

/// <summary>
/// Development tools for THE PALE
/// Provides screenshot capture and debug utilities for LLM iteration loop
/// </summary>
public static class DevTools
{
    private static string screenshotPath = "Screenshots";
    
    /// <summary>
    /// Capture a screenshot and save to Screenshots folder
    /// </summary>
    [UnityEngine.ContextMenu("Capture Screenshot")]
    public static void CaptureScreenshot(string name = "debug")
    {
        // Ensure directory exists
        if (!System.IO.Directory.Exists(screenshotPath))
        {
            System.IO.Directory.CreateDirectory(screenshotPath);
        }
        
        string filename = $"{screenshotPath}/{name}_{System.DateTime.Now:yyyyMMdd_HHmmss}.png";
        ScreenCapture.CaptureScreenshot(filename);
        Debug.Log($"[DevTools] Screenshot saved: {filename}");
    }
    
    /// <summary>
    /// Log a message with DevTools prefix
    /// </summary>
    public static void Log(string message)
    {
        Debug.Log($"[DevTools] {message}");
    }
    
    /// <summary>
    /// Test method to verify script compilation
    /// </summary>
    [RuntimeInitializeOnLoadMethod]
    static void OnGameStart()
    {
        Debug.Log("[DevTools] THE PALE DevTools initialized - Ready for LLM iteration!");
    }
}
