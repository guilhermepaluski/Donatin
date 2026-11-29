namespace Donatin.Domain.Enums;

// como o item chega de quem doa até quem recebe (usado na campanha e no anúncio)
// Entrega: quem doa leva o item · Coleta: quem recebe busca o item com quem doa
public enum ReceiveOption
{
  Coleta,
  Entrega,
  ColetaOuEntrega
}

public static class ReceiveOptionExtensions
{
  // a campanha (ou o anúncio) define o método; só quando aceita os dois a pessoa escolhe (null = não escolheu)
  public static DonationMethod? ResolveMethod(this ReceiveOption receiveOption, DonationMethod? chosen) => receiveOption switch
  {
    ReceiveOption.Entrega => DonationMethod.Entrega,
    ReceiveOption.Coleta => DonationMethod.Coleta,
    ReceiveOption.ColetaOuEntrega => chosen,
    _ => throw new ArgumentOutOfRangeException(nameof(receiveOption))
  };
}
