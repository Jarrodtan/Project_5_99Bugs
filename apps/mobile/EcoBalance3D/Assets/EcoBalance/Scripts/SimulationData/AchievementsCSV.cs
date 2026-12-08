using UnityEngine;
using TMPro;

/// <summary>
/// End-of-run summary text (days, peak Blue Sheep, peak Snow Leopards) from the run's <see cref="DataLogging"/>.
/// </summary>
public class AchievementsCSV : MonoBehaviour
{
    public DataLogging Logging;
    public TextMeshPro Titletxt;
    public TextMeshPro Detailstxt;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        GenSummary();
    }

    public void GenSummary()
    {
        if (Logging == null) {   // was "!= null": the summary was never written when the logger existed
            Debug.LogWarning("DataLogger is missing!");
            return;
        }

        int total_days = Logging.GetTotalTicks();
        int sheep_amt = Logging.GetPeakBS();
        int leopard_amt = Logging.GetPeakSL();

        if (Titletxt != null)
        {
            Titletxt.text = StoryText.Get("AchievementsCSV.ecobalance_adventure", "EcoBalance Adventure");
        }

        if (Detailstxt != null) {
            Detailstxt.text = StoryText.Format("AchievementsCSV.summary", "• Days Explored: <b>{0}</b>\n• Peak Blue Sheep Herd: <b>{1}</b> 🐑\n• Peak Snow Leopards: <b>{2}</b> 🐆\n\n", total_days, sheep_amt, leopard_amt) +
                StoryText.Get("AchievementsCSV.great_job_on_exploring_the", "<i>Great job on exploring the mountains! Check your Field Journal to see what cases you unlocked!</i>");
        }

    }
}
