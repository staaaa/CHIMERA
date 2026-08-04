namespace Character.Combat
{
    public interface IDamagable
    {
        public void TakeDamage(float amount, TypeOfDamage source);
        public void Heal(float amount);
    }
}