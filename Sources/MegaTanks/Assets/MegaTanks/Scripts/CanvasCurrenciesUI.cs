namespace MegaTanks
{
    public sealed partial class CanvasGameUI
    {
        public UnityEngine.Sprite CurrencyIcon(CurrencyType currency) => View(UIScreen.Home).Get<UnityEngine.UI.Image>("Currency Balances/"+currency+"/Icon").sprite;
        void BindCurrencies()
        {
            game.Wallet.Changed += RefreshCurrencies;
            RefreshCurrencies();
        }
        void RefreshCurrencies()
        {
            string balances = "PARTS  " + game.Wallet.Parts.ToString("N0") +
                "     PET FOOD  " + game.Wallet.PetFood.ToString("N0") +
                "     GEMS  " + game.Wallet.Gems.ToString("N0");
            foreach (var screen in new[] { UIScreen.Home, UIScreen.Equipment, UIScreen.Crew })
            {
                var view = View(screen);
                if(view.GetComponent<CrewHtmlScreen>()!=null||view.GetComponent<EquipmentHtmlScreen>()!=null)continue;
                Text(view, "Currency Balances", balances);
                Text(view, "Currency Balances/Parts/Amount", game.Wallet.Parts.ToString("N0"));
                Text(view, "Currency Balances/PetFood/Amount", game.Wallet.PetFood.ToString("N0"));
                Text(view, "Currency Balances/Gems/Amount", game.Wallet.Gems.ToString("N0"));
            }
        }
    }
}
