param([int]$Handle)
# Asks Word's window, through UI Automation, what text it gives: read-only, nothing is clicked or typed.
Add-Type -AssemblyName UIAutomationClient, UIAutomationTypes, WindowsBase
$A = [System.Windows.Automation.AutomationElement]
$TP = [System.Windows.Automation.TextPattern]
function Show([string]$s) { ($s -replace "`r", '\r' -replace "`n", '\n' -replace "`v", '\v' -replace [char]7, '\a' -replace [char]1, '\x01' -replace [char]0xB, '\v' -replace [char]0xC, '\f' -replace [char]0x13, '\x13' -replace [char]0x14, '\x14' -replace [char]0x15, '\x15' -replace [char]2, '\x02' -replace [char]0xFFFC, '￼') }
function Rects($range) { ($range.GetBoundingRectangles() | ForEach-Object { '[{0:0},{1:0} {2:0}x{3:0}]' -f $_.X, $_.Y, $_.Width, $_.Height }) -join ' ' }
function Timed([scriptblock]$b) { $w = [Diagnostics.Stopwatch]::StartNew(); $r = & $b; "{0} ms" -f $w.ElapsedMilliseconds | Write-Host -NoNewline; Write-Host ''; $r }

$window = $A::FromHandle([IntPtr]$Handle)
"window: $($window.Current.Name) / $($window.Current.ClassName)"
$cond = New-Object System.Windows.Automation.PropertyCondition($A::IsTextPatternAvailableProperty, $true)
$withText = $window.FindAll([System.Windows.Automation.TreeScope]::Descendants, $cond)
"elements with the text pattern: $($withText.Count)"
foreach ($e in $withText) { "  {0} | {1} | {2} | {3} | hwnd {4}" -f $e.Current.ControlType.ProgrammaticName, $e.Current.ClassName, $e.Current.Name, $e.Current.BoundingRectangle, $e.Current.NativeWindowHandle }
Add-Type -Namespace Probe -Name Win -MemberDefinition '[DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern IntPtr FindWindowEx(IntPtr parent, IntPtr after, string className, string title);'
# The document's own window, _WwF > _WwB > _WwG: a search of the whole tree for it can come back empty.
$documentWindow = [IntPtr]$Handle
foreach ($class in '_WwF', '_WwB', '_WwG') { $documentWindow = [Probe.Win]::FindWindowEx($documentWindow, [IntPtr]::Zero, $class, [NullString]::Value) }
if ($documentWindow -eq [IntPtr]::Zero) { throw "No document window (_WwF > _WwB > _WwG) in window $Handle" }
$document = $A::FromHandle($documentWindow)
$text = $document.GetCurrentPattern($TP::Pattern)
"supported selection: $($text.SupportedTextSelection)"
$all = $text.DocumentRange
"--- the whole text:"
Show ($all.GetText(-1))
"--- paragraphs:"
$p = $all.Clone()
$p.MoveEndpointByRange([System.Windows.Automation.Text.TextPatternRangeEndpoint]::End, $p, [System.Windows.Automation.Text.TextPatternRangeEndpoint]::Start)
for ($i = 0; $i -lt 14; $i++) {
    $para = $p.Clone(); $para.ExpandToEnclosingUnit([System.Windows.Automation.Text.TextUnit]::Paragraph)
    "[$i] '$(Show ($para.GetText(-1)))'"
    "     rects: $(Rects $para)"
    $moved = $p.Move([System.Windows.Automation.Text.TextUnit]::Paragraph, 1)
    if ($moved -eq 0) { break }
}
"--- children of the document:"
$walker = [System.Windows.Automation.TreeWalker]::RawViewWalker
$child = $walker.GetFirstChild($document); $n = 0
while ($child -ne $null -and $n -lt 30) { "  {0} | {1} | {2} | {3}" -f $child.Current.ControlType.ProgrammaticName, $child.Current.ClassName, $child.Current.Name, $child.Current.BoundingRectangle; $child = $walker.GetNextSibling($child); $n++ }
"--- selection:"
foreach ($s in $text.GetSelection()) { "  '$(Show ($s.GetText(-1)))' rects $(Rects $s)" }
