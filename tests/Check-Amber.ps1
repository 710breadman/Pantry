$ErrorActionPreference = 'Stop'
$app = Join-Path $PSScriptRoot '../src/DevToolsCurator.App'
$views = [xml](Get-Content (Join-Path $app MainWindow.xaml) -Raw)
$nav = $views.SelectNodes("//*[@Command='{Binding NavigateCommand}' and @AutomationProperties.Name]")
if (($nav.CommandParameter -join '|') -ne 'Dashboard|New PC Setup|Tools|Updates|Issues|Reports') { throw 'Navigation order changed' }
foreach ($view in $nav) {
    if (!$view.SelectSingleNode(".//*[@Binding='{Binding CurrentView}' and @Value='$($view.CommandParameter)']")) { throw 'Missing active navigation state' }
}
foreach ($theme in 'Light','Dark') {
    $dictionary = [xml](Get-Content (Join-Path $app "$theme.xaml") -Raw)
    $keys = @{}
    foreach ($brush in $dictionary.DocumentElement.ChildNodes) {
        if ($brush.NodeType -eq 'Element') { $keys[$brush.GetAttribute('x:Key')] = $brush.Color }
    }
    if ($keys.PrimaryBrush -ne '#FFB33E') { throw "Missing Amber accent in $theme" }
    foreach ($file in Get-ChildItem $app -Filter '*.xaml') {
        foreach ($match in [regex]::Matches((Get-Content $file.FullName -Raw),'DynamicResource (\w+Brush)\}')) {
            if (!$keys.ContainsKey($match.Groups[1].Value)) { throw "Missing $match in $theme" }
        }
    }
}
'PASS Amber navigation and theme resources'
