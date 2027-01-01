using System;
using System.IO;
using System.Text;
using Question = CivicObserver.LocalModel.Question;

namespace CivicObserver
{
    internal static class DecisionClientChecks
    {
        private const string Shop = "{\"model\":\"nemotron-3.5-decision:8b\",\"answers\":{\"Shop\":{" +
            "\"type\":\"choice\",\"choice\":\"allow\",\"probabilities\":{\"allow\":0.75,\"defer\":0.25}," +
            "\"confidence\":0.65}},\"usage\":{\"input_tokens\":174,\"output_tokens\":1}}";

        private static bool Rejected(string wire)
        {
            if (wire == Shop) throw new InvalidOperationException("Malformed fixture did not change");
            try { DecisionClient.Parse(Encoding.UTF8.GetBytes(wire), Question.Shop); }
            catch (Exception e)
            {
                // Malformed JSON and duplicate keys can fail in the serializer before contract checks.
                var cause = e.GetBaseException();
                if (cause is InvalidDataException || cause is ArgumentException ||
                    cause is System.Runtime.Serialization.SerializationException || cause is System.Xml.XmlException ||
                    cause is FormatException || cause is OverflowException) return true;
                throw;
            }
            return false;
        }

        internal static void Run(Action<bool, string> check)
        {
            var answer = DecisionClient.Parse(Encoding.UTF8.GetBytes(Shop), Question.Shop);
            check(answer.Valid && answer.Scored && answer.Action == Choice.Allow && answer.Selection == "allow" &&
                answer.Vote == Ballot.Pending && answer.Scores.Count == 2 && answer.Scores["allow"] == 0.75 &&
                answer.Scores["defer"] == 0.25 && answer.Confidence == 0.65 && answer.Input == 174 &&
                answer.Output == 1 && answer.Reason == null, "preserve scores and usage without a generated reason");

            foreach (Question q in Enum.GetValues(typeof(Question)))
            {
                var labels = LocalModel.Options(q);
                string key = q == Question.RenamedQuote ? "WholesaleQuote" : q == Question.RenamedAnswer ? "CounterAnswer" :
                    q == Question.RenamedCounter ? "CounterQuote" : q == Question.RenamedTake ? "TakeQuote" :
                    q == Question.CoverageAB || q == Question.CoverageBA ? "Coverage" :
                    q == Question.MealABC || q == Question.MealCBA ||
                    q == Question.BorrowOrDecline || q == Question.LoanAB || q == Question.LoanBA ||
                    q == Question.LoanGate || q == Question.SwappedStores || q == Question.BuyHere || q == Question.SwapBuy ? "BothStores" :
                    q == Question.NorthAsSouth ? "NorthOnly" : q == Question.SouthAsNorth ? "SouthOnly" :
                    q == Question.RecoveryReverse ? "Recovery" :
                    q == Question.FastReverse ? "FastOnly" : q == Question.SaverReverse ? "SaverOnly" : q.ToString();
                string json = DecisionClient.Payload("A \"snapshot\".\nGive your main reason in 5 to 10 words. " +
                    "Then choose a label. Give a reason in 5 to 10 words. Give a short reason.", q);
                check(json.Contains("factually correct") == (key == "Coverage") &&
                    json.Contains("\"model\":\"" + DecisionClient.Model + "\"") &&
                    json.Contains("\"questions\":{\"" + key + "\":{") && json.Contains("\"type\":\"choice\"") &&
                    json.Contains("\"state\":\"A \\\"snapshot\\\".") && json.Contains("Choose a label.\"") &&
                    !json.Contains("\n") && !json.Contains("reason"),
                    "one named question with escaped state and no prose request for " + q);
                foreach (string selected in labels)
                {
                    string probabilities = string.Join(",", Array.ConvertAll(labels, label =>
                        "\"" + label + "\":" + (label == selected ? "1" : "0")));
                    string wire = "{\"model\":\"" + DecisionClient.Model + "\",\"answers\":{\"" + key + "\":{" +
                        "\"type\":\"choice\",\"choice\":\"" + selected + "\",\"probabilities\":{" + probabilities + "}}}}";
                    var parsed = DecisionClient.Parse(Encoding.UTF8.GetBytes(wire), q);
                    Choice action = q != Question.Shop ? Choice.Unchanged :
                        selected == "allow" ? Choice.Allow : Choice.Defer;
                    Ballot vote = q != Question.Poll ? Ballot.Pending :
                        selected == "reserve" ? Ballot.Reserve : Ballot.Restock;
                    check(json.Contains("\"" + selected + "\":\"") && parsed.Selection == selected &&
                        parsed.Action == action && parsed.Vote == vote && parsed.Scores[selected] == 1 &&
                        parsed.Confidence == null && parsed.Input == -1 && parsed.Output == -1,
                        "only the matching question can map " + q + " to " + selected);
                }
            }
            var tie = DecisionClient.Parse(Encoding.UTF8.GetBytes(Shop.Replace("0.75", "0.5")
                .Replace("0.25", "0.5")), Question.Shop);
            check(tie.Selection == "allow", "retain Ollama's choice on a tie");
            foreach (string bad in new[] {
                "null", "{}", "{", new string('x', 65537),
                Shop.Replace(DecisionClient.Model, "nemotron-mini:latest"),
                Shop.Replace("\"Shop\"", "\"Poll\""), Shop.Replace("\"Shop\":", "\"Poll\":{},\"Shop\":"),
                Shop.Replace("\"type\":\"choice\"", "\"type\":\"score\""),
                Shop.Replace("\"choice\":\"allow\"", "\"choice\":\"defer\""),
                Shop.Replace("\"choice\":\"allow\"", "\"choice\":\"buy\""),
                Shop.Replace(",\"defer\":0.25", ""), Shop.Replace("defer", "manual"),
                Shop.Replace("0.75", "0.55"), Shop.Replace("0.75", "1.01").Replace("0.25", "-0.01"),
                Shop.Replace("0.75", "0.75,\"allow\":0.75"), Shop.Replace("0.75", "0.75,\"buy\":0"),
                Shop.Replace("0.75", "NaN"), Shop.Replace("0.75", "1e999"),
                Shop.Replace("0.75", "\"0.75\""), Shop.Replace("0.75", "null"),
                Shop.Replace("0.65", "1.1"), Shop.Replace("0.65", "false"),
                Shop.Replace("174", "-1"), Shop.Replace("174", "null"),
                Shop.Replace("\"answers\":", "\"error\":\"failed\",\"answers\":") })
                check(Rejected(bad), "malformed or inconsistent Decision answer must fail closed");

            bool bounded = false;
            try { DecisionClient.Payload(new string('"', 40000), Question.Shop); }
            catch (InvalidDataException) { bounded = true; }
            check(bounded, "bound the serialized request including escaped characters");
        }
    }
}
