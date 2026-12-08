param([int]$Handle, [double]$ScrollTo = -1)
# Scrolls the test document (only when asked), then lists every paragraph's boxes and the hidden characters: read-only otherwise.
Add-Type -AssemblyName UIAutomationClient, UIAutomationTypes, WindowsBase
$A = [System.Windows.Automation.AutomationElement]
$TP = [System.Windows.Automation.TextPattern]
$Unit = [System.Windows.Automation.Text.TextUnit]
$End = [System.Windows.Automation.Text.TextPatternRangeEndpoint]
function Show([string]$s) { ($s -replace "`r", '\r' -replace "`n", '\n' -replace [char]7, '\a' -replace [char]0xB, '\v' -replace [char]0xC, '\f' -replace [char]1, '\x01' -replace [char]2, '\x02') }
function Rects($range) { ($range.GetBoundingRectangles() | ForEach-Object { '[{0:0},{1:0} {2:0}x{3:0}]' -f $_.X, $_.Y, $_.Width, $_.Height }) -join ' ' }

$window = $A::FromHandle([IntPtr]$Handle)
Add-Type -Namespace Probe -Name Win -MemberDefinition '[DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern IntPtr FindWindowEx(IntPtr parent, IntPtr after, string className, string title);'
# The document's own window, _WwF > _WwB > _WwG: a search of the whole tree for it can come back empty.
$documentWindow = [IntPtr]$Handle
foreach ($class in '_WwF', '_WwB', '_WwG') { $documentWindow = [Probe.Win]::FindWindowEx($documentWindow, [IntPtr]::Zero, $class, [NullString]::Value) }
if ($documentWindow -eq [IntPtr]::Zero) { throw "No document window (_WwF > _WwB > _WwG) in window $Handle" }
$document = $A::FromHandle($documentWindow)
if ($ScrollTo -ge 0) {
    $scroll = $document.GetCurrentPattern([System.Windows.Automation.ScrollPattern]::Pattern)
    "scrollable: $($scroll.Current.VerticallyScrollable) at $($scroll.Current.VerticalScrollPercent)%"
    $scroll.SetScrollPercent(-1, $ScrollTo)
    Start-Sleep -Milliseconds 500
}
$text = $document.GetCurrentPattern($TP::Pattern)
$p = $text.DocumentRange.Clone()
$p.MoveEndpointByRange($End::End, $p, $End::Start)
for ($i = 0; $i -lt 14; $i++) {
    $para = $p.Clone(); $para.ExpandToEnclosingUnit($Unit::Paragraph)
    $s = $para.GetText(-1)
    "[$i] '$(Show $s.Substring(0, [Math]::Min(60, $s.Length)))' $(Rects $para)"
    if ($p.Move($Unit::Paragraph, 1) -eq 0) { break }
}
# The children of the page, as UI Automation's tree has them.
$walker = [System.Windows.Automation.TreeWalker]::RawViewWalker
function Walk($e, $depth) {
    if ($depth -gt 4) { return }
    $c = $walker.GetFirstChild($e)
    while ($c -ne $null) {
        ('  ' * $depth) + "$($c.Current.ControlType.ProgrammaticName) '$($c.Current.Name)' $($c.Current.BoundingRectangle) text:$($c.GetCurrentPropertyValue($A::IsTextPatternAvailableProperty))"
        Walk $c ($depth + 1)
        $c = $walker.GetNextSibling($c)
    }
}
Walk $document 1
