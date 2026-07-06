using System;
using BackEnd.Models;

namespace BackEnd.Services
{
    public class TransactionCategorizer : ITransactionCategorizer
    {
        public (string Category, CostBehavior? CostBehavior) Categorize(TransactionType type, string description, string vendorCustomer, decimal amount)
        {
            if (type == TransactionType.Revenue)
            {
                return ("Sales/Revenue", null);
            }

            // Normalise inputs for case-insensitive keyword matching
            string desc = (description ?? string.Empty).ToLowerInvariant();
            string vendor = (vendorCustomer ?? string.Empty).ToLowerInvariant();

            // 1. Rent & Office Space (Fixed)
            if (ContainsAny(desc, vendor, "rent", "lease", "office space", "coworking", "wework", "office rent"))
            {
                return ("Rent", CostBehavior.Fixed);
            }

            // 2. Payroll & Compensation (Fixed)
            if (ContainsAny(desc, vendor, "payroll", "salary", "wage", "direct deposit", "stipend", "compensation"))
            {
                return ("Payroll", CostBehavior.Fixed);
            }

            // 3. Software/SaaS (Fixed)
            if (ContainsAny(desc, vendor, "aws", "amazon web services", "azure", "google cloud", "gcp", "slack", "github", "zoom", "microsoft 365", "office 365", "adobe", "salesforce", "hubspot", "jira", "confluence", "figma", "stripe", "paypal", "software", "saas"))
            {
                return ("Software/SaaS", CostBehavior.Fixed);
            }

            // 4. Utilities (Fixed)
            if (ContainsAny(desc, vendor, "utility", "electricity", "water", "gas", "internet", "comcast", "at&t", "verizon", "broadband", "power"))
            {
                return ("Utilities", CostBehavior.Fixed);
            }

            // 5. Marketing & Advertising (Variable)
            if (ContainsAny(desc, vendor, "marketing", "ads", "google ads", "facebook ads", "meta ads", "advertising", "newsletter", "mailchimp", "pr agency"))
            {
                return ("Marketing", CostBehavior.Variable);
            }

            // 6. Travel & Lodging (Variable)
            if (ContainsAny(desc, vendor, "uber", "lyft", "taxi", "hotel", "airbnb", "flight", "airline", "travel", "train", "booking.com", "expedia"))
            {
                return ("Travel", CostBehavior.Variable);
            }

            // 7. Supplies & Operations (Variable)
            if (ContainsAny(desc, vendor, "office depot", "staples", "amazon", "walmart", "supplies", "stationery", "printing", "shipping", "ups", "fedex", "postage", "courier", "inventory"))
            {
                return ("Supplies/Operations", CostBehavior.Variable);
            }

            // 8. Professional Services (Variable)
            if (ContainsAny(desc, vendor, "consultant", "legal", "lawyer", "audit", "accountant", "accounting", "tax", "advisor", "consulting"))
            {
                return ("Professional Services", CostBehavior.Variable);
            }

            // Fallback for expense
            return ("Miscellaneous Expense", CostBehavior.Variable);
        }

        private static bool ContainsAny(string desc, string vendor, params string[] keywords)
        {
            foreach (var keyword in keywords)
            {
                if (desc.Contains(keyword, StringComparison.OrdinalIgnoreCase) || 
                    vendor.Contains(keyword, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }
            return false;
        }
    }
}
