using System.Collections.Generic;
using System.Globalization;
using UnityEngine.UI;

/// <summary>Confirm button for a panel whose slider values are saved as they are, without scoring.</summary>
public class SurveyConfirmButtonPart3 : SurveyPanelSubmit
{
    protected override void AddColumns(Slider[] sliders, List<string> header, List<string> values)
    {
        foreach (Slider slider in sliders)
        {
            header.Add(slider.name);
            values.Add(slider.value.ToString("F9", CultureInfo.InvariantCulture));
        }
    }
}
