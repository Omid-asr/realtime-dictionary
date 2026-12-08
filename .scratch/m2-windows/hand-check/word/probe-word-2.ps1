param([int]$Handle, [string]$Points = '')
# Words and their boxes, the range at a point, and character counts, through UI Automation: read-only.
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
$text = $document.GetCurrentPattern($TP::Pattern)
"document at $($document.Current.BoundingRectangle)"

# The words of the second paragraph, as Word's word unit has them.
$p = $text.DocumentRange.Clone()
$p.MoveEndpointByRange($End::End, $p, $End::Start)
$p.Move($Unit::Paragraph, 1) | Out-Null
$para = $p.Clone(); $para.ExpandToEnclosingUnit($Unit::Paragraph)
"paragraph 1 has $($para.GetText(-1).Length) characters as text"
$w = $para.Clone(); $w.MoveEndpointByRange($End::End, $w, $End::Start)
for ($i = 0; $i -lt 40; $i++) {
    $word = $w.Clone(); $word.ExpandToEnclosingUnit($Unit::Word)
    $before = $para.Clone(); $before.MoveEndpointByRange($End::End, $word, $End::Start)
    "  {0,3} '{1}' {2}" -f $before.GetText(-1).Length, (Show ($word.GetText(-1))), (Rects $word)
    if ($w.Move($Unit::Word, 1) -eq 0) { break }
}

# Characters around the footnote: does the reference mark count as a character?
$c = $para.Clone(); $c.MoveEndpointByRange($End::End, $c, $End::Start)
$moved = $c.Move($Unit::Character, 165)
$c.MoveEndpointByUnit($End::End, $Unit::Character, 12) | Out-Null
"moved $moved characters; the 12 after: '$(Show ($c.GetText(-1)))' $(Rects $c)"
$t = $para.GetText(-1); "  in the text at 165: '$(Show ($t.Substring(165, 12)))'"

foreach ($pt in ($Points -split ';' | Where-Object { $_ })) {
    $x, $y = $pt -split ','
    $sw = [Diagnostics.Stopwatch]::StartNew()
    $at = $text.RangeFromPoint((New-Object System.Windows.Point([double]$x, [double]$y)))
    $ms1 = $sw.ElapsedMilliseconds
    $ch = $at.Clone(); $ch.ExpandToEnclosingUnit($Unit::Character)
    $wd = $at.Clone(); $wd.ExpandToEnclosingUnit($Unit::Word)
    $pa = $at.Clone(); $pa.ExpandToEnclosingUnit($Unit::Paragraph)
    $before = $pa.Clone(); $before.MoveEndpointByRange($End::End, $at, $End::Start)
    $ms2 = $sw.ElapsedMilliseconds
    "point ($x,$y) in $ms1 ms, all in $ms2 ms: degenerate '$(Show ($at.GetText(-1)))' char '$(Show ($ch.GetText(-1)))' $(Rects $ch) word '$(Show ($wd.GetText(-1)))' $(Rects $wd) at $($before.GetText(-1).Length) of paragraph '$(Show ($pa.GetText(-1)).Substring(0, [Math]::Min(50, $pa.GetText(-1).Length)))...'"
    $el = $A::FromPoint((New-Object System.Windows.Point([double]$x, [double]$y)))
    "   element there: $($el.Current.ControlType.ProgrammaticName) '$($el.Current.Name)' $($el.Current.ClassName)"
}
